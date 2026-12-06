using System;
using System.Collections.Generic;
using System.Linq;

namespace ClaudeUtilisation.Core
{
    /// <summary>One usage limit (5-hour session, 7-day week, or a per-model weekly limit).</summary>
    internal sealed class UsageLimit
    {
        public UsageLimit(string key, double? utilization, DateTimeOffset? resetsAt)
        {
            Key = key;
            Utilization = utilization;
            ResetsAt = resetsAt;
        }

        /// <summary>API key, e.g. "five_hour", "seven_day", "seven_day_opus".</summary>
        public string Key { get; }

        /// <summary>Percentage used, clamped to 0–100; null when unknown.</summary>
        public double? Utilization { get; private set; }

        /// <summary>When the window resets; null when the window has not started.</summary>
        public DateTimeOffset? ResetsAt { get; private set; }

        public double? Percent => Utilization.HasValue ? Math.Max(0.0, Math.Min(100.0, Utilization.Value)) : (double?)null;

        /// <summary>Zeroes the limit locally once its reset time has passed. Returns true if it changed.</summary>
        public bool ApplyResetIfDue(DateTimeOffset now)
        {
            if (ResetsAt.HasValue && ResetsAt.Value <= now)
            {
                Utilization = 0;
                ResetsAt = null;
                return true;
            }
            return false;
        }

        internal static UsageLimit FromJson(string key, Dictionary<string, object> o)
        {
            return o == null ? null : new UsageLimit(key, o.GetDouble("utilization"), o.GetDate("resets_at"));
        }
    }

    /// <summary>Optional pay-as-you-go usage beyond the plan limits.</summary>
    internal sealed class ExtraUsage
    {
        public bool Enabled { get; set; }
        public double? Utilization { get; set; }
        public double? UsedCredits { get; set; }
        public double? MonthlyLimit { get; set; }
    }

    /// <summary>A snapshot of the usage endpoint's answer.</summary>
    internal sealed class UsageSnapshot
    {
        public const string SessionKey = "five_hour";
        public const string WeekKey = "seven_day";
        public static readonly TimeSpan SessionLength = TimeSpan.FromHours(5);
        public static readonly TimeSpan WeekLength = TimeSpan.FromDays(7);

        public UsageLimit Session { get; set; }
        public UsageLimit Week { get; set; }
        public List<UsageLimit> WeekByModel { get; } = new List<UsageLimit>();
        public ExtraUsage Extra { get; set; }

        /// <summary>Human-readable name of the data source (claude.ai or Claude Code).</summary>
        public string Source { get; set; }
        public string OrganizationName { get; set; }

        public IEnumerable<UsageLimit> AllLimits
        {
            get
            {
                if (Session != null) yield return Session;
                if (Week != null) yield return Week;
                foreach (var l in WeekByModel) yield return l;
            }
        }

        /// <summary>Parses the JSON object returned by claude.ai or api.anthropic.com usage endpoints.</summary>
        public static UsageSnapshot FromJson(Dictionary<string, object> o)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            var s = new UsageSnapshot
            {
                Session = UsageLimit.FromJson(SessionKey, o.GetObject(SessionKey)),
                Week = UsageLimit.FromJson(WeekKey, o.GetObject(WeekKey)),
            };
            foreach (var kv in o.Where(kv => kv.Key.StartsWith(WeekKey + "_", StringComparison.Ordinal)).OrderBy(kv => ModelOrder(kv.Key)))
            {
                var obj = kv.Value as Dictionary<string, object>;
                if (obj == null || obj.GetDouble("utilization") == null) continue;
                s.WeekByModel.Add(UsageLimit.FromJson(kv.Key, obj));
            }
            var extra = o.GetObject("extra_usage");
            if (extra != null)
            {
                s.Extra = new ExtraUsage
                {
                    Enabled = extra.GetBool("is_enabled"),
                    Utilization = extra.GetDouble("utilization"),
                    UsedCredits = extra.GetDouble("used_credits"),
                    MonthlyLimit = extra.GetDouble("monthly_limit"),
                };
            }
            return s;
        }

        private static int ModelOrder(string key)
        {
            switch (key)
            {
                case "seven_day_opus": return 0;
                case "seven_day_sonnet": return 1;
                case "seven_day_oauth_apps": return 2;
                default: return 3;
            }
        }

        /// <summary>Zeroes every limit whose reset time has passed. Returns true if anything changed.</summary>
        public bool ApplyLocalResets(DateTimeOffset now)
        {
            bool changed = false;
            foreach (var l in AllLimits) changed |= l.ApplyResetIfDue(now);
            return changed;
        }

        /// <summary>Earliest future reset among all limits, or null.</summary>
        public DateTimeOffset? NextReset(DateTimeOffset now)
        {
            DateTimeOffset? min = null;
            foreach (var l in AllLimits)
            {
                if (l.ResetsAt.HasValue && l.ResetsAt.Value > now && (!min.HasValue || l.ResetsAt.Value < min.Value))
                    min = l.ResetsAt;
            }
            return min;
        }

        /// <summary>Fraction (0–1) of the current 5-hour session elapsed, or null if no session is running.</summary>
        public double? SessionProgress(DateTimeOffset now)
        {
            var r = Session?.ResetsAt;
            if (!r.HasValue) return null;
            var left = r.Value - now;
            if (left <= TimeSpan.Zero) return null;
            return Clamp01(1.0 - left.TotalSeconds / SessionLength.TotalSeconds);
        }

        internal static double Clamp01(double v) => Math.Max(0.0, Math.Min(1.0, v));
    }

    /// <summary>
    /// Remembers the weekly reset time so the week bar keeps moving even when the API
    /// reports no active weekly window, rolling it forward one week at a time.
    /// </summary>
    internal static class WeekClock
    {
        public static DateTimeOffset? NextWeeklyReset(DateTimeOffset? fromApi, DateTimeOffset? remembered, DateTimeOffset now)
        {
            var d = fromApi ?? remembered;
            if (!d.HasValue) return null;
            var v = d.Value;
            while (v <= now) v = v.Add(UsageSnapshot.WeekLength);
            return v;
        }

        public static double? Progress(DateTimeOffset? nextReset, DateTimeOffset now)
        {
            if (!nextReset.HasValue) return null;
            var left = nextReset.Value - now;
            return UsageSnapshot.Clamp01(1.0 - left.TotalSeconds / UsageSnapshot.WeekLength.TotalSeconds);
        }
    }
}
