import Foundation

public enum PopupRowKind { case usageBar, timeBar, text, errorText, separator }

public struct PopupRow {
    public var kind: PopupRowKind
    public var title: String = ""
    /// 0–100 for bars.
    public var percent: Double?
    public var subtitle: String?

    public init(kind: PopupRowKind, title: String = "", percent: Double? = nil, subtitle: String? = nil) {
        self.kind = kind
        self.title = title
        self.percent = percent
        self.subtitle = subtitle
    }
}

/// Everything the detail popup needs to know, captured at one instant.
public struct PopupState {
    public var usage: UsageSnapshot?
    public var weeklyReset: Date?
    public var lastSuccess: Date?
    public var lastError: String?
    public var updateVersion: String?
    public var claudeDesktopVersion: String?
    public var claudeDesktopUpdate: String?
    public var appVersion: String

    public init(appVersion: String) { self.appVersion = appVersion }
}

/// Builds the popup rows (pure logic, no drawing). Same content as the Windows popup.
public enum PopupContent {
    public static func build(_ st: PopupState, now: Date, _ t: Strings) -> [PopupRow] {
        var rows: [PopupRow] = []
        if let u = st.usage {
            rows.append(PopupRow(kind: .usageBar, title: t.sessionTitle, percent: u.session?.percent,
                                 subtitle: Formatting.reset(u.session?.resetsAt, now: now, t)))
            if let sp = u.sessionProgress(now) {
                rows.append(PopupRow(kind: .timeBar, title: t.sessionElapsedTitle, percent: sp * 100,
                                     subtitle: t.format(t.elapsedOfSessionFormat,
                                                        Formatting.span(sp * UsageSnapshot.sessionLength, t))))
            }
            rows.append(PopupRow(kind: .usageBar, title: t.weekTitle, percent: u.week?.percent,
                                 subtitle: Formatting.reset(u.week?.resetsAt, now: now, t)))
            if let wp = WeekClock.progress(st.weeklyReset, now: now), let wr = st.weeklyReset {
                rows.append(PopupRow(kind: .timeBar, title: t.weekElapsedTitle, percent: wp * 100,
                                     subtitle: t.format(t.elapsedOfWeekFormat,
                                                        Formatting.span(wp * UsageSnapshot.weekLength, t),
                                                        Formatting.when(wr, now: now, t))))
            }
            for m in u.weekByModel {
                rows.append(PopupRow(kind: .usageBar, title: t.weekModelPrefix + modelName(m.key, t), percent: m.percent,
                                     subtitle: Formatting.reset(m.resetsAt, now: now, t)))
            }
            if let e = u.extra {
                rows.append(PopupRow(kind: .separator))
                var text = e.enabled ? t.extraEnabled : t.extraDisabled
                if e.enabled, let ut = e.utilization { text += t.format(t.extraOfMonthlyCapFormat, String(format: "%.0f", ut)) }
                if e.enabled, let used = e.usedCredits, let cap = e.monthlyLimit {
                    text += String(format: " (%.2f / %.2f)", used / 100, cap / 100)
                }
                rows.append(PopupRow(kind: .text, title: text))
            }
        } else {
            rows.append(PopupRow(kind: .text, title: t.noData))
        }

        rows.append(PopupRow(kind: .separator))
        if let last = st.lastSuccess, let u = st.usage {
            let ago = max(0, Int(now.timeIntervalSince(last).rounded(.down)))
            let f = DateFormatter()
            f.dateFormat = "HH:mm:ss"
            var text = t.format(t.dataFromFormat, f.string(from: last), ago, u.source)
            if let org = u.organizationName, !org.isEmpty { text += " · " + org }
            rows.append(PopupRow(kind: .text, title: text))
        }
        if let err = st.lastError, !err.isEmpty { rows.append(PopupRow(kind: .errorText, title: t.errorPrefix + err)) }
        if let v = st.updateVersion, !v.isEmpty { rows.append(PopupRow(kind: .text, title: t.format(t.updateAvailableFormat, v))) }
        if let cv = st.claudeDesktopVersion, !cv.isEmpty {
            let text = (st.claudeDesktopUpdate ?? "").isEmpty
                ? t.format(t.popupClaudeDesktopFormat, cv)
                : t.format(t.popupClaudeDesktopUpdateFormat, cv, st.claudeDesktopUpdate!)
            rows.append(PopupRow(kind: .text, title: text))
        }
        rows.append(PopupRow(kind: .text, title: t.format(t.footerFormat, st.appVersion)))
        return rows
    }

    static func modelName(_ key: String, _ t: Strings) -> String {
        switch key {
        case "seven_day_opus": return t.modelOpus
        case "seven_day_sonnet": return t.modelSonnet
        case "seven_day_oauth_apps": return t.modelOAuthApps
        default: return String(key.dropFirst("seven_day_".count)).replacingOccurrences(of: "_", with: " ")
        }
    }
}
