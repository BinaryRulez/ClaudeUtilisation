import Foundation

/// One usage limit (5-hour session, 7-day week, or a per-model weekly limit).
public final class UsageLimit {
    /// API key, e.g. "five_hour", "seven_day", "seven_day_opus".
    public let key: String
    /// Percentage used as reported; nil when unknown.
    public private(set) var utilization: Double?
    /// When the window resets; nil when the window has not started.
    public private(set) var resetsAt: Date?

    public init(key: String, utilization: Double?, resetsAt: Date?) {
        self.key = key
        self.utilization = utilization
        self.resetsAt = resetsAt
    }

    /// Percentage clamped to 0–100.
    public var percent: Double? { utilization.map { max(0, min(100, $0)) } }

    /// Zeroes the limit locally once its reset time has passed. Returns true if it changed.
    @discardableResult
    public func applyResetIfDue(_ now: Date) -> Bool {
        if let r = resetsAt, r <= now {
            utilization = 0
            resetsAt = nil
            return true
        }
        return false
    }

    static func from(key: String, _ o: [String: Any]?) -> UsageLimit? {
        guard let o = o else { return nil }
        return UsageLimit(key: key, utilization: JSONValue.double(o["utilization"]), resetsAt: JSONValue.date(o["resets_at"]))
    }
}

/// Optional pay-as-you-go usage beyond the plan limits.
public struct ExtraUsage {
    public var enabled: Bool
    public var utilization: Double?
    public var usedCredits: Double?
    public var monthlyLimit: Double?
}

/// A snapshot of the usage endpoint's answer.
public final class UsageSnapshot {
    public static let sessionKey = "five_hour"
    public static let weekKey = "seven_day"
    public static let sessionLength: TimeInterval = 5 * 3600
    public static let weekLength: TimeInterval = 7 * 86400

    public var session: UsageLimit?
    public var week: UsageLimit?
    public var weekByModel: [UsageLimit] = []
    public var extra: ExtraUsage?
    /// Human-readable name of the data source (claude.ai or Claude Code).
    public var source: String = ""
    public var organizationName: String?

    public init() {}

    public var allLimits: [UsageLimit] { [session, week].compactMap { $0 } + weekByModel }

    /// Parses the JSON object returned by claude.ai or api.anthropic.com usage endpoints.
    public static func from(json o: [String: Any]) -> UsageSnapshot {
        let s = UsageSnapshot()
        s.session = UsageLimit.from(key: sessionKey, o[sessionKey] as? [String: Any])
        s.week = UsageLimit.from(key: weekKey, o[weekKey] as? [String: Any])
        let models = o.keys.filter { $0.hasPrefix(weekKey + "_") }.sorted { (modelOrder($0), $0) < (modelOrder($1), $1) }
        for k in models {
            guard let obj = o[k] as? [String: Any], JSONValue.double(obj["utilization"]) != nil,
                  let l = UsageLimit.from(key: k, obj) else { continue }
            s.weekByModel.append(l)
        }
        if let e = o["extra_usage"] as? [String: Any] {
            s.extra = ExtraUsage(
                enabled: (e["is_enabled"] as? Bool) ?? false,
                utilization: JSONValue.double(e["utilization"]),
                usedCredits: JSONValue.double(e["used_credits"]),
                monthlyLimit: JSONValue.double(e["monthly_limit"]))
        }
        return s
    }

    public static func from(data: Data) throws -> UsageSnapshot {
        guard let o = try JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            throw NSError(domain: "ClaudeUtilisation", code: 1, userInfo: [NSLocalizedDescriptionKey: "Unexpected usage data."])
        }
        return from(json: o)
    }

    private static func modelOrder(_ key: String) -> Int {
        switch key {
        case "seven_day_opus": return 0
        case "seven_day_sonnet": return 1
        case "seven_day_oauth_apps": return 2
        default: return 3
        }
    }

    /// Zeroes every limit whose reset time has passed. Returns true if anything changed.
    @discardableResult
    public func applyLocalResets(_ now: Date) -> Bool {
        var changed = false
        for l in allLimits where l.applyResetIfDue(now) { changed = true }
        return changed
    }

    /// Earliest future reset among all limits, or nil.
    public func nextReset(_ now: Date) -> Date? {
        allLimits.compactMap { $0.resetsAt }.filter { $0 > now }.min()
    }

    /// Fraction (0–1) of the current 5-hour session elapsed, or nil if no session is running.
    public func sessionProgress(_ now: Date) -> Double? {
        guard let r = session?.resetsAt else { return nil }
        let left = r.timeIntervalSince(now)
        if left <= 0 { return nil }
        return clamp01(1 - left / UsageSnapshot.sessionLength)
    }
}

public func clamp01(_ v: Double) -> Double { max(0, min(1, v)) }

/// Remembers the weekly reset so the week bar keeps moving even when the API reports no active
/// weekly window, rolling it forward one week at a time.
public enum WeekClock {
    public static func nextWeeklyReset(fromApi: Date?, remembered: Date?, now: Date) -> Date? {
        guard var v = fromApi ?? remembered else { return nil }
        while v <= now { v = v.addingTimeInterval(UsageSnapshot.weekLength) }
        return v
    }

    public static func progress(_ nextReset: Date?, now: Date) -> Double? {
        guard let r = nextReset else { return nil }
        return clamp01(1 - r.timeIntervalSince(now) / UsageSnapshot.weekLength)
    }
}

/// Lenient readers for JSONSerialization values.
public enum JSONValue {
    public static func double(_ v: Any?) -> Double? {
        if let n = v as? NSNumber, !(v is Bool) { return n.doubleValue }
        if let s = v as? String { return Double(s) }
        return nil
    }

    /// ISO 8601 with any number of fractional digits ("2026-12-07T20:00:00.123456+00:00").
    public static func date(_ v: Any?) -> Date? {
        guard var s = v as? String, !s.isEmpty else { return nil }
        if let r = s.range(of: #"\.\d+"#, options: .regularExpression) { s.removeSubrange(r) }
        let f = ISO8601DateFormatter()
        f.formatOptions = [.withInternetDateTime]
        return f.date(from: s)
    }
}
