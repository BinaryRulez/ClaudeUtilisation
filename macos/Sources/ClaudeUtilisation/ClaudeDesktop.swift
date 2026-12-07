import AppKit
import ClaudeUtilisationCore

/// The Claude desktop app as installed on this Mac.
struct ClaudeDesktopInstall {
    let url: URL
    let version: AppVersion
    let bundleId: String
}

/// Detects the Claude desktop app, finds its latest version and installs it.
enum ClaudeDesktop {
    static let knownBundleIds = ["com.anthropic.claudefordesktop"]

    /// Anthropic's documented "latest universal installer" endpoint: it redirects to the versioned package.
    static let latestRedirect = URL(string: "https://claude.ai/api/desktop/darwin/universal/pkg/latest/redirect")!

    static func detect() -> ClaudeDesktopInstall? {
        var candidates: [URL] = knownBundleIds.compactMap { NSWorkspace.shared.urlForApplication(withBundleIdentifier: $0) }
        candidates.append(URL(fileURLWithPath: "/Applications/Claude.app"))
        candidates.append(FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Applications/Claude.app"))
        var best: ClaudeDesktopInstall?
        for url in candidates {
            guard let info = Bundle(url: url)?.infoDictionary,
                  let v = AppVersion(info["CFBundleShortVersionString"] as? String) else { continue }
            let id = info["CFBundleIdentifier"] as? String ?? ""
            // Claude Code's CLI or another "Claude.app" is not the desktop app.
            guard id.lowercased().contains("anthropic") else { continue }
            if best == nil || v > best!.version { best = ClaudeDesktopInstall(url: url, version: v, bundleId: id) }
        }
        return best
    }

    private final class NoRedirect: NSObject, URLSessionTaskDelegate {
        func urlSession(_ session: URLSession, task: URLSessionTask, willPerformHTTPRedirection response: HTTPURLResponse,
                        newRequest request: URLRequest, completionHandler: @escaping (URLRequest?) -> Void) {
            completionHandler(nil)
        }
    }

    private static let noRedirectSession = URLSession(configuration: .ephemeral, delegate: NoRedirect(), delegateQueue: nil)

    static func latest() async throws -> ClaudeDesktopRelease {
        var req = URLRequest(url: latestRedirect, timeoutInterval: 20)
        req.httpMethod = "GET"
        let (_, resp) = try await noRedirectSession.data(for: req)
        guard let http = resp as? HTTPURLResponse else { throw AppError("claude.ai: no answer") }
        guard let location = http.value(forHTTPHeaderField: "Location") else {
            throw AppError("claude.ai: HTTP \(http.statusCode) without a download link.")
        }
        let absolute = URL(string: location, relativeTo: latestRedirect)?.absoluteString ?? location
        guard let r = ClaudeDesktopRelease.parse(absolute) else { throw AppError("Unexpected download link: \(absolute)") }
        return r
    }

    /// Downloads the official package, quits Claude, installs it with administrator rights
    /// (macOS asks for the password) and reopens Claude if it was running.
    static func update(_ installed: ClaudeDesktopInstall, to release: ClaudeDesktopRelease) async throws {
        guard let url = URL(string: release.url), url.host == ClaudeDesktopRelease.downloadHost, url.scheme == "https" else {
            throw AppError("Refusing to download from \(release.url)")
        }
        let (tmp, resp) = try await URLSession.shared.download(from: url)
        guard (resp as? HTTPURLResponse)?.statusCode == 200 else { throw AppError("Download failed.") }
        let pkg = FileManager.default.temporaryDirectory.appendingPathComponent("Claude-\(release.version).pkg")
        try? FileManager.default.removeItem(at: pkg)
        try FileManager.default.moveItem(at: tmp, to: pkg)
        defer { try? FileManager.default.removeItem(at: pkg) }

        // Only install a package signed by Anthropic.
        let signature = (try? Updater.run("/usr/sbin/pkgutil", ["--check-signature", pkg.path])) ?? ""
        guard signature.contains("Anthropic") else { throw AppError("The package is not signed by Anthropic.") }

        let wasRunning = await MainActor.run { () -> Bool in
            let apps = NSRunningApplication.runningApplications(withBundleIdentifier: installed.bundleId)
            apps.forEach { $0.terminate() }
            return !apps.isEmpty
        }
        if wasRunning {
            for _ in 0..<40 {
                let left = await MainActor.run { NSRunningApplication.runningApplications(withBundleIdentifier: installed.bundleId) }
                if left.isEmpty { break }
                try await Task.sleep(nanoseconds: 500_000_000)
            }
            await MainActor.run { NSRunningApplication.runningApplications(withBundleIdentifier: installed.bundleId).forEach { $0.forceTerminate() } }
        }

        let shell = "/usr/sbin/installer -pkg \(Updater.quote(pkg.path)) -target /"
        let apple = "do shell script \"\(shell.replacingOccurrences(of: "\\", with: "\\\\").replacingOccurrences(of: "\"", with: "\\\""))\" with administrator privileges"
        do {
            _ = try await Task.detached { try Updater.run("/usr/bin/osascript", ["-e", apple]) }.value
        } catch {
            if wasRunning { await reopen(installed) }
            throw error
        }
        if wasRunning { await reopen(installed) }
    }

    private static func reopen(_ installed: ClaudeDesktopInstall) async {
        let url = detect()?.url ?? installed.url
        await MainActor.run {
            NSWorkspace.shared.openApplication(at: url, configuration: NSWorkspace.OpenConfiguration()) { _, _ in }
        }
    }
}
