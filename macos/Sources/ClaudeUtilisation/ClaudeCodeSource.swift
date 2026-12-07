import Foundation
import ClaudeUtilisationCore

/// Fallback source: when Claude Code is signed in on this Mac, its OAuth token (in
/// ~/.claude/.credentials.json or the "Claude Code-credentials" Keychain item) gives access
/// to the same usage data on api.anthropic.com.
enum ClaudeCodeSource {
    private static let usageUrl = URL(string: "https://api.anthropic.com/api/oauth/usage")!
    private static let betaHeader = "oauth-2025-04-20"
    private static var keychainRefused = false

    static func accessToken() -> String? {
        var dir = ProcessInfo.processInfo.environment["CLAUDE_CONFIG_DIR"] ?? ""
        if dir.isEmpty { dir = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".claude").path }
        if let data = FileManager.default.contents(atPath: (dir as NSString).appendingPathComponent(".credentials.json")),
           let token = parse(data) {
            return token
        }
        // On macOS Claude Code keeps its credentials in the login Keychain. macOS asks for access,
        // so a refusal is remembered until the next launch instead of asking every 5 minutes.
        if keychainRefused { return nil }
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/usr/bin/security")
        p.arguments = ["find-generic-password", "-s", "Claude Code-credentials", "-w"]
        let out = Pipe()
        p.standardOutput = out
        p.standardError = Pipe()
        do {
            try p.run()
            p.waitUntilExit()
        } catch { return nil }
        guard p.terminationStatus == 0 else {
            // 44 = no such item (Claude Code not signed in), anything else = access refused.
            if p.terminationStatus != 44 { keychainRefused = true }
            return nil
        }
        return parse(out.fileHandleForReading.readDataToEndOfFile())
    }

    private static func parse(_ data: Data) -> String? {
        guard let o = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let oauth = o["claudeAiOauth"] as? [String: Any],
              let token = oauth["accessToken"] as? String, !token.isEmpty else { return nil }
        if let exp = JSONValue.double(oauth["expiresAt"]), Date(timeIntervalSince1970: exp / 1000) < Date() { return nil }
        return token
    }

    static func fetch(token: String, _ t: Strings) async throws -> UsageSnapshot {
        var req = URLRequest(url: usageUrl, timeoutInterval: 20)
        req.setValue("Bearer " + token, forHTTPHeaderField: "Authorization")
        req.setValue(betaHeader, forHTTPHeaderField: "anthropic-beta")
        req.setValue("application/json", forHTTPHeaderField: "Accept")
        let (data, resp) = try await URLSession.shared.data(for: req)
        let code = (resp as? HTTPURLResponse)?.statusCode ?? 0
        if code == 401 || code == 403 { throw AppError(t.format(t.errUnauthorized, code)) }
        guard (200..<300).contains(code) else { throw AppError("api.anthropic.com: HTTP \(code)") }
        let s = try UsageSnapshot.from(data: data)
        s.source = t.sourceClaudeCode
        return s
    }
}

/// Gets usage from claude.ai (web view), falling back to Claude Code's credentials.
@MainActor
final class UsageService {
    let web: WebSession

    init(settings: Settings) {
        web = WebSession(sessionKeyProvider: { settings.sessionKey })
    }

    func fetch(_ t: Strings) async throws -> UsageSnapshot {
        web.strings = t
        do {
            return try await web.fetch()
        } catch {
            let webError = error
            let token = await Task.detached { ClaudeCodeSource.accessToken() }.value
            if let token = token { return try await ClaudeCodeSource.fetch(token: token, t) }
            throw webError
        }
    }
}
