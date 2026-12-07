using System;
using System.Collections.Generic;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.UI
{
    internal enum PopupRowKind { UsageBar, TimeBar, Text, ErrorText, Separator }

    internal sealed class PopupRow
    {
        public PopupRowKind Kind;
        public string Title;
        /// <summary>0–100 for bars.</summary>
        public double? Percent;
        public string Subtitle;
    }

    /// <summary>Everything the detail popup needs to know, captured at one instant.</summary>
    internal sealed class PopupState
    {
        public UsageSnapshot Usage;
        public DateTimeOffset? WeeklyReset;
        public DateTime? LastSuccess;
        public string LastError;
        public string UpdateVersion;
        /// <summary>Installed Claude desktop app version, null when unknown or not installed.</summary>
        public string ClaudeDesktopVersion;
        /// <summary>Newer Claude desktop app version, null when up to date.</summary>
        public string ClaudeDesktopUpdate;
    }

    /// <summary>Builds the popup rows (pure logic, no drawing).</summary>
    internal static class PopupContent
    {
        public static List<PopupRow> Build(PopupState st, DateTimeOffset now, Strings t)
        {
            var rows = new List<PopupRow>();
            var u = st.Usage;
            if (u != null)
            {
                rows.Add(new PopupRow
                {
                    Kind = PopupRowKind.UsageBar, Title = t.SessionTitle, Percent = u.Session?.Percent,
                    Subtitle = Formatting.Reset(u.Session?.ResetsAt, now, t),
                });
                var sp = u.SessionProgress(now);
                if (sp.HasValue)
                {
                    rows.Add(new PopupRow
                    {
                        Kind = PopupRowKind.TimeBar, Title = t.SessionElapsedTitle, Percent = sp.Value * 100,
                        Subtitle = string.Format(t.Culture, t.ElapsedOfSessionFormat,
                            Formatting.Span(TimeSpan.FromSeconds(sp.Value * UsageSnapshot.SessionLength.TotalSeconds), t)),
                    });
                }
                rows.Add(new PopupRow
                {
                    Kind = PopupRowKind.UsageBar, Title = t.WeekTitle, Percent = u.Week?.Percent,
                    Subtitle = Formatting.Reset(u.Week?.ResetsAt, now, t),
                });
                var wp = WeekClock.Progress(st.WeeklyReset, now);
                if (wp.HasValue)
                {
                    rows.Add(new PopupRow
                    {
                        Kind = PopupRowKind.TimeBar, Title = t.WeekElapsedTitle, Percent = wp.Value * 100,
                        Subtitle = string.Format(t.Culture, t.ElapsedOfWeekFormat,
                            Formatting.Span(TimeSpan.FromSeconds(wp.Value * UsageSnapshot.WeekLength.TotalSeconds), t),
                            Formatting.When(st.WeeklyReset.Value, now.ToLocalTime().DateTime, t)),
                    });
                }
                foreach (var m in u.WeekByModel)
                {
                    rows.Add(new PopupRow
                    {
                        Kind = PopupRowKind.UsageBar, Title = t.WeekModelPrefix + ModelName(m.Key, t), Percent = m.Percent,
                        Subtitle = Formatting.Reset(m.ResetsAt, now, t),
                    });
                }
                if (u.Extra != null)
                {
                    rows.Add(new PopupRow { Kind = PopupRowKind.Separator });
                    string text = u.Extra.Enabled ? t.ExtraEnabled : t.ExtraDisabled;
                    if (u.Extra.Enabled && u.Extra.Utilization.HasValue)
                        text += string.Format(t.Culture, t.ExtraOfMonthlyCapFormat, u.Extra.Utilization.Value);
                    if (u.Extra.Enabled && u.Extra.UsedCredits.HasValue && u.Extra.MonthlyLimit.HasValue)
                        text += string.Format(t.Culture, " ({0:N2} / {1:N2})", u.Extra.UsedCredits.Value / 100, u.Extra.MonthlyLimit.Value / 100);
                    rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = text });
                }
            }
            else
            {
                rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = t.NoData });
            }

            rows.Add(new PopupRow { Kind = PopupRowKind.Separator });
            if (st.LastSuccess.HasValue && u != null)
            {
                int ago = Math.Max(0, (int)Math.Floor((now.LocalDateTime - st.LastSuccess.Value).TotalSeconds));
                string text = string.Format(t.Culture, t.DataFromFormat, st.LastSuccess.Value.ToString("HH:mm:ss", t.Culture), ago, u.Source);
                if (!string.IsNullOrEmpty(u.OrganizationName)) text += " · " + u.OrganizationName;
                rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = text });
            }
            if (!string.IsNullOrEmpty(st.LastError))
                rows.Add(new PopupRow { Kind = PopupRowKind.ErrorText, Title = t.ErrorPrefix + st.LastError });
            if (!string.IsNullOrEmpty(st.UpdateVersion))
                rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = string.Format(t.Culture, t.UpdateAvailableFormat, st.UpdateVersion) });
            if (!string.IsNullOrEmpty(st.ClaudeDesktopVersion))
            {
                string text = string.IsNullOrEmpty(st.ClaudeDesktopUpdate)
                    ? string.Format(t.Culture, t.PopupClaudeDesktopFormat, st.ClaudeDesktopVersion)
                    : string.Format(t.Culture, t.PopupClaudeDesktopUpdateFormat, st.ClaudeDesktopVersion, st.ClaudeDesktopUpdate);
                rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = text });
            }
            rows.Add(new PopupRow { Kind = PopupRowKind.Text, Title = string.Format(t.Culture, t.FooterFormat, AppInfo.VersionString) });
            return rows;
        }

        private static string ModelName(string key, Strings t)
        {
            switch (key)
            {
                case "seven_day_opus": return t.ModelOpus;
                case "seven_day_sonnet": return t.ModelSonnet;
                case "seven_day_oauth_apps": return t.ModelOAuthApps;
                default: return key.Substring("seven_day_".Length).Replace('_', ' ');
            }
        }
    }
}
