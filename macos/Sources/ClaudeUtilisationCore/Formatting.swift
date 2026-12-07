import Foundation

/// Second-precise durations and dates in the active language.
public enum Formatting {
    /// "4 d 09 h 12 min 05 s", "3 h 40 min 12 s", "12 min 05 s", "7 s".
    public static func span(_ interval: TimeInterval, _ t: Strings) -> String {
        let total = max(0, Int(interval.rounded(.down)))
        let days = total / 86400, h = (total % 86400) / 3600, m = (total % 3600) / 60, s = total % 60
        if days >= 1 { return String(format: "%d %@ %02d h %02d min %02d s", days, t.daysUnit, h, m, s) }
        if h >= 1 { return String(format: "%d h %02d min %02d s", h, m, s) }
        if m >= 1 { return String(format: "%d min %02d s", m, s) }
        return "\(s) s"
    }

    /// "today at 02:10:00", "tomorrow at …", or a full date, in local time.
    public static func when(_ date: Date, now: Date, _ t: Strings, calendar: Calendar = .current) -> String {
        let time = DateFormatter()
        time.locale = t.locale
        time.calendar = calendar
        time.timeZone = calendar.timeZone
        time.dateFormat = "HH:mm:ss"
        let hms = time.string(from: date)
        if calendar.isDate(date, inSameDayAs: now) { return t.today.replacingOccurrences(of: "{0}", with: hms) }
        if let tomorrow = calendar.date(byAdding: .day, value: 1, to: now), calendar.isDate(date, inSameDayAs: tomorrow) {
            return t.tomorrow.replacingOccurrences(of: "{0}", with: hms)
        }
        time.dateFormat = t.dateFormat
        return time.string(from: date)
    }

    public static func reset(_ resetsAt: Date?, now: Date, _ t: Strings) -> String {
        guard let r = resetsAt else { return t.noResetScheduled }
        return t.format(t.resetsFormat, when(r, now: now, t), span(r.timeIntervalSince(now), t))
    }

    public static func percent(_ value: Double?) -> String {
        guard let v = value else { return "—" }
        return String(format: "%.0f %%", v)
    }
}
