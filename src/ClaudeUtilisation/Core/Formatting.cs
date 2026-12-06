using System;
using System.Globalization;

namespace ClaudeUtilisation.Core
{
    /// <summary>Second-precise durations and dates in the active language.</summary>
    internal static class Formatting
    {
        /// <summary>"4 d 09 h 12 min 05 s", "3 h 40 min 12 s", "12 min 05 s", "7 s".</summary>
        public static string Span(TimeSpan ts, Strings t)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            var c = CultureInfo.InvariantCulture;
            int days = (int)Math.Floor(ts.TotalDays);
            if (days >= 1)
                return string.Format(c, "{0} {1} {2:00} h {3:00} min {4:00} s", days, t.DaysUnit, ts.Hours, ts.Minutes, ts.Seconds);
            if (ts.Hours >= 1)
                return string.Format(c, "{0} h {1:00} min {2:00} s", ts.Hours, ts.Minutes, ts.Seconds);
            if (ts.Minutes >= 1)
                return string.Format(c, "{0} min {1:00} s", ts.Minutes, ts.Seconds);
            return string.Format(c, "{0} s", ts.Seconds);
        }

        /// <summary>"today at 02:10:00", "tomorrow at …", or a full date, in local time.</summary>
        public static string When(DateTimeOffset when, DateTime nowLocal, Strings t)
        {
            var local = when.ToLocalTime().DateTime;
            string time = local.ToString("HH:mm:ss", t.Culture);
            if (local.Date == nowLocal.Date) return string.Format(t.Culture, t.Today, time);
            if (local.Date == nowLocal.Date.AddDays(1)) return string.Format(t.Culture, t.Tomorrow, time);
            return local.ToString(t.DateFormat, t.Culture);
        }

        public static string Reset(DateTimeOffset? resetsAt, DateTimeOffset now, Strings t)
        {
            if (!resetsAt.HasValue) return t.NoResetScheduled;
            return string.Format(t.Culture, t.ResetsFormat,
                When(resetsAt.Value, now.ToLocalTime().DateTime, t),
                Span(resetsAt.Value - now, t));
        }

        public static string Percent(double? value, Strings t)
        {
            return value.HasValue ? string.Format(t.Culture, "{0:0} %", value.Value) : "—";
        }
    }
}
