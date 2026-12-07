import Foundation

/// A three-part version (major.minor.patch), compared numerically.
public struct AppVersion: Comparable, CustomStringConvertible {
    public let major: Int, minor: Int, patch: Int

    public init(_ major: Int, _ minor: Int, _ patch: Int) {
        self.major = major
        self.minor = minor
        self.patch = patch
    }

    /// "v1.2.3", "1.2", "18.35363.2.0", "2.0.1-beta" → three parts; nil when not a version.
    public init?(_ text: String?) {
        guard var s = text?.trimmingCharacters(in: .whitespacesAndNewlines), !s.isEmpty else { return nil }
        if s.hasPrefix("v") || s.hasPrefix("V") { s.removeFirst() }
        if let dash = s.firstIndex(of: "-") { s = String(s[..<dash]) }
        let parts = s.split(separator: ".", omittingEmptySubsequences: false).map { Int($0) }
        guard parts.count >= 2, parts.count <= 4, parts.allSatisfy({ $0 != nil && $0! >= 0 }) else { return nil }
        self.init(parts[0]!, parts[1]!, parts.count > 2 ? parts[2]! : 0)
    }

    public var description: String { "\(major).\(minor).\(patch)" }

    public static func < (a: AppVersion, b: AppVersion) -> Bool {
        (a.major, a.minor, a.patch) < (b.major, b.minor, b.patch)
    }
}

/// A GitHub release of ClaudeUtilisation.
public struct ReleaseInfo {
    public let version: AppVersion
    public let macZipUrl: String?
    public let pageUrl: String?

    public static let macAssetName = "ClaudeUtilisation-macOS.zip"

    /// Parses GitHub's "latest release" JSON.
    public static func parse(_ json: [String: Any]) -> ReleaseInfo? {
        guard let v = AppVersion(json["tag_name"] as? String) else { return nil }
        var zip: String?
        for a in (json["assets"] as? [[String: Any]]) ?? [] where (a["name"] as? String)?.caseInsensitiveCompare(macAssetName) == .orderedSame {
            zip = a["browser_download_url"] as? String
        }
        return ReleaseInfo(version: v, macZipUrl: zip, pageUrl: json["html_url"] as? String)
    }
}

/// The newest Claude desktop build for macOS, from Anthropic's "latest" redirect.
public struct ClaudeDesktopRelease {
    public let version: AppVersion
    public let url: String

    public static let downloadHost = "downloads.claude.ai"

    /// https://downloads.claude.ai/releases/darwin/universal/1.2.3/Claude-….pkg → 1.2.3.
    /// Only https links on downloads.claude.ai with a version folder are accepted.
    public static func parse(_ url: String?) -> ClaudeDesktopRelease? {
        guard let url = url, let u = URL(string: url), u.scheme == "https",
              u.host?.lowercased() == downloadHost else { return nil }
        for component in u.pathComponents.reversed() {
            if component.range(of: #"^\d+(\.\d+){1,3}$"#, options: .regularExpression) != nil, let v = AppVersion(component) {
                return ClaudeDesktopRelease(version: v, url: url)
            }
        }
        return nil
    }
}
