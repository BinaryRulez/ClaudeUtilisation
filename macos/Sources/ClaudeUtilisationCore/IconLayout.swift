import Foundation

/// Horizontal layout of the menu bar icon, left to right (same as the Windows tray icon):
/// session time (20 %) | session usage (rest) | 2-px black separator | week usage (rest) | week time (20 %).
/// All columns span the full icon height. The split is symmetric.
public struct IconLayout: Equatable {
    public static let separatorWidth = 2
    public static let timeBarRatio = 0.20

    public let width: Int
    /// End of the session time bar / start of the session gauge.
    public let b1: Int
    /// Start of the separator.
    public let b2: Int
    /// End of the separator / start of the week gauge.
    public let b3: Int
    /// End of the week gauge / start of the week time bar.
    public let b4: Int

    public var sessionTimeWidth: Int { b1 }
    public var sessionGaugeWidth: Int { b2 - b1 }
    public var weekGaugeWidth: Int { b4 - b3 }
    public var weekTimeWidth: Int { width - b4 }

    public init(width: Int) {
        precondition(width >= 8)
        let b1 = max(1, Int((Double(width) * IconLayout.timeBarRatio).rounded(.toNearestOrAwayFromZero)))
        let b2 = (width - IconLayout.separatorWidth) / 2
        self.width = width
        self.b1 = b1
        self.b2 = b2
        self.b3 = b2 + IconLayout.separatorWidth
        self.b4 = width - b1
    }

    /// Number of filled pixels for a fraction of a bar of the given length.
    public static func fill(_ length: Int, _ fraction: Double, atLeastOneIfPositive: Bool) -> Int {
        var n = Int((Double(length) * clamp01(fraction)).rounded(.toNearestOrAwayFromZero))
        if atLeastOneIfPositive && fraction > 0 && n < 1 { n = 1 }
        return n
    }
}

/// What the menu bar icon shows.
public struct IconState {
    public var hasData = false
    public var sessionPercent: Double?
    public var sessionTime: Double?
    public var weekPercent: Double?
    public var weekTime: Double?

    public init(hasData: Bool = false, sessionPercent: Double? = nil, sessionTime: Double? = nil,
                weekPercent: Double? = nil, weekTime: Double? = nil) {
        self.hasData = hasData
        self.sessionPercent = sessionPercent
        self.sessionTime = sessionTime
        self.weekPercent = weekPercent
        self.weekTime = weekTime
    }
}
