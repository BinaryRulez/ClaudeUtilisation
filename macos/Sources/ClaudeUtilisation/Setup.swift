import AppKit
import UserNotifications
import ClaudeUtilisationCore

/// Start at login through a per-user LaunchAgent (works for apps that are not notarized).
enum Autostart {
    static func enable() {
        let plist: [String: Any] = [
            "Label": AppInfo.launchAgentLabel,
            "ProgramArguments": ["/usr/bin/open", Bundle.main.bundlePath],
            "RunAtLoad": true,
            "ProcessType": "Interactive",
        ]
        do {
            let url = AppInfo.launchAgentFile
            try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
            let data = try PropertyListSerialization.data(fromPropertyList: plist, format: .xml, options: 0)
            if (try? Data(contentsOf: url)) != data { try data.write(to: url, options: .atomic) }
        } catch {
            Log.error("Could not enable start at login", error)
        }
    }

    /// "Quit" removes the login item; launching the app again restores it.
    static func disable() {
        try? FileManager.default.removeItem(at: AppInfo.launchAgentFile)
    }
}

/// Notification Center banners (the macOS equivalent of the Windows balloon tips).
enum Notifier {
    private static let delegate = ClickDelegate()

    static func requestPermission() {
        UNUserNotificationCenter.current().delegate = delegate
        UNUserNotificationCenter.current().requestAuthorization(options: [.alert]) { _, _ in }
    }

    /// - Parameter onClick: what a click on the banner does (nothing by default).
    @MainActor
    static func show(_ text: String, title: String = AppInfo.name, onClick: (@MainActor () -> Void)? = nil) {
        Log.info("Notice: " + text)
        let c = UNMutableNotificationContent()
        c.title = title
        c.body = text
        let id = UUID().uuidString
        delegate.action = onClick.map { (id, $0) }
        UNUserNotificationCenter.current().add(UNNotificationRequest(identifier: id, content: c, trigger: nil))
    }

    private final class ClickDelegate: NSObject, UNUserNotificationCenterDelegate {
        /// For the last banner only: an older one no longer does anything.
        @MainActor var action: (id: String, run: @MainActor () -> Void)?

        func userNotificationCenter(_ center: UNUserNotificationCenter, didReceive response: UNNotificationResponse,
                                    withCompletionHandler completionHandler: @escaping () -> Void) {
            let id = response.notification.request.identifier
            let clicked = response.actionIdentifier == UNNotificationDefaultActionIdentifier
            Task { @MainActor in
                if clicked, let a = self.action, a.id == id {
                    self.action = nil
                    a.run()
                }
            }
            completionHandler()
        }
    }
}

/// Checks GitHub releases and replaces this app bundle with a newer version.
enum Updater {
    private static let latestApi = URL(string: "https://api.github.com/repos/\(AppInfo.repoOwner)/\(AppInfo.repoName)/releases/latest")!

    /// The release or its file is gone.
    struct Withdrawn: Error {}

    static func latest() async throws -> ReleaseInfo {
        var req = URLRequest(url: latestApi, timeoutInterval: 20)
        req.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
        req.setValue("\(AppInfo.name)/\(AppInfo.versionString)", forHTTPHeaderField: "User-Agent")
        let (data, resp) = try await URLSession.shared.data(for: req)
        let code = (resp as? HTTPURLResponse)?.statusCode ?? 0
        if code == 404 { throw Withdrawn() }
        guard code == 200, let o = try JSONSerialization.jsonObject(with: data) as? [String: Any],
              let r = ReleaseInfo.parse(o) else { throw AppError("GitHub: HTTP \(code)") }
        return r
    }

    static func isNewer(_ r: ReleaseInfo?) -> Bool { r.map { $0.version > AppInfo.version } ?? false }

    /// Downloads the zip, unpacks it, then a helper script swaps the bundles once this process has exited
    /// and starts the new version.
    static func install(_ r: ReleaseInfo) async throws {
        guard let s = r.macZipUrl, let url = URL(string: s) else { throw AppError("No \(ReleaseInfo.macAssetName) in the release.") }
        let work = FileManager.default.temporaryDirectory.appendingPathComponent("\(AppInfo.name)-update-\(UUID().uuidString)")
        try FileManager.default.createDirectory(at: work, withIntermediateDirectories: true)
        let (tmp, resp) = try await URLSession.shared.download(from: url)
        let code = (resp as? HTTPURLResponse)?.statusCode
        if code == 404 { throw Withdrawn() }
        guard code == 200 else { throw AppError("Download failed.") }
        let zip = work.appendingPathComponent("app.zip")
        try FileManager.default.moveItem(at: tmp, to: zip)
        try run("/usr/bin/ditto", ["-x", "-k", zip.path, work.path])
        let newApp = work.appendingPathComponent("\(AppInfo.name).app")
        guard FileManager.default.fileExists(atPath: newApp.path) else { throw AppError("The archive has no \(AppInfo.name).app.") }

        let dest = Bundle.main.bundlePath
        let script = """
        while kill -0 \(ProcessInfo.processInfo.processIdentifier) 2>/dev/null; do sleep 0.3; done
        rm -rf \(quote(dest))
        mv \(quote(newApp.path)) \(quote(dest))
        xattr -dr com.apple.quarantine \(quote(dest)) 2>/dev/null
        open \(quote(dest))
        rm -rf \(quote(work.path))
        """
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/bin/bash")
        p.arguments = ["-c", script]
        try p.run()
        await MainActor.run { NSApp.terminate(nil) }
    }

    @discardableResult
    static func run(_ tool: String, _ args: [String]) throws -> String {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: tool)
        p.arguments = args
        let out = Pipe()
        p.standardOutput = out
        p.standardError = out
        try p.run()
        let data = out.fileHandleForReading.readDataToEndOfFile()
        p.waitUntilExit()
        let text = String(data: data, encoding: .utf8) ?? ""
        if p.terminationStatus != 0 {
            throw AppError(text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                           ? "\((tool as NSString).lastPathComponent) failed (\(p.terminationStatus))" : text)
        }
        return text
    }

    static func quote(_ s: String) -> String { "'" + s.replacingOccurrences(of: "'", with: "'\\''") + "'" }
}

/// Removes the app, its login item, preferences, Keychain entry, sign-in and data.
enum Uninstaller {
    static func run(settings: Settings, web: WebSession) async {
        Autostart.disable()
        settings.eraseAll()
        await web.eraseWebsiteData()
        try? FileManager.default.removeItem(at: AppInfo.dataDir)
        let bundle = Bundle.main.bundleURL
        await MainActor.run {
            NSWorkspace.shared.recycle([bundle]) { _, error in
                if let error = error { Log.error("Could not move the app to the Trash", error) }
                Task { @MainActor in NSApp.terminate(nil) }
            }
        }
    }
}
