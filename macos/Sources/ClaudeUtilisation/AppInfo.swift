import AppKit
import ClaudeUtilisationCore

/// Names, version and well-known paths of the macOS app.
enum AppInfo {
    static let name = "ClaudeUtilisation"
    static let bundleId = "io.github.binaryrulez.ClaudeUtilisation"
    static let repoOwner = "BinaryRulez"
    static let repoName = "ClaudeUtilisation"
    static let repoUrl = "https://github.com/\(repoOwner)/\(repoName)"
    static let usagePageUrl = "https://claude.ai/settings/usage"

    static var versionString: String {
        (Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String) ?? "0.0.0"
    }

    static var version: AppVersion { AppVersion(versionString) ?? AppVersion(0, 0, 0) }

    /// ~/Library/Application Support/ClaudeUtilisation (log).
    static var dataDir: URL {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        let dir = base.appendingPathComponent(name, isDirectory: true)
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        return dir
    }

    static var logFile: URL { dataDir.appendingPathComponent("error.log") }

    static var launchAgentLabel: String { bundleId }

    static var launchAgentFile: URL {
        FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/LaunchAgents/\(launchAgentLabel).plist")
    }
}

/// Appends to error.log (trimmed when it grows past 512 KB).
enum Log {
    private static let queue = DispatchQueue(label: "log")

    static func info(_ message: String) { write("INFO ", message) }
    static func error(_ message: String, _ error: Error? = nil) {
        write("ERROR", error.map { "\(message): \($0.localizedDescription)" } ?? message)
    }

    private static func write(_ level: String, _ message: String) {
        let line = "\(ISO8601DateFormatter().string(from: Date())) \(level) \(message)\n"
        queue.async {
            let url = AppInfo.logFile
            if let attrs = try? FileManager.default.attributesOfItem(atPath: url.path),
               let size = attrs[.size] as? Int, size > 512 * 1024 {
                try? FileManager.default.removeItem(at: url)
            }
            if let h = try? FileHandle(forWritingTo: url) {
                h.seekToEndOfFile()
                h.write(Data(line.utf8))
                try? h.close()
            } else {
                try? Data(line.utf8).write(to: url)
            }
        }
    }
}

struct AppError: LocalizedError {
    let message: String
    init(_ message: String) { self.message = message }
    var errorDescription: String? { message }
}
