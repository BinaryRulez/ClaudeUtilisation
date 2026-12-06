using System;
using ClaudeUtilisation.Core;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class UsageSnapshotTests
    {
        private const string Sample = @"{
            ""five_hour"": { ""utilization"": 27.0, ""resets_at"": ""2026-12-01T01:10:00.264681+00:00"" },
            ""seven_day"": { ""utilization"": 10, ""resets_at"": ""2026-12-06T07:00:00+00:00"" },
            ""seven_day_oauth_apps"": null,
            ""seven_day_sonnet"": { ""utilization"": 3, ""resets_at"": ""2026-12-06T07:00:00+00:00"" },
            ""seven_day_opus"": { ""utilization"": null, ""resets_at"": null },
            ""extra_usage"": { ""is_enabled"": true, ""utilization"": 12.5, ""used_credits"": 1234, ""monthly_limit"": 5000 }
        }";

        private static UsageSnapshot Parse() => UsageSnapshot.FromJson(Json.ParseObject(Sample));

        [Fact]
        public void ParsesLimits()
        {
            var s = Parse();
            Assert.Equal(27.0, s.Session.Percent.Value);
            Assert.Equal(10.0, s.Week.Percent.Value);
            Assert.Single(s.WeekByModel); // null and utilization-less buckets are skipped
            Assert.Equal("seven_day_sonnet", s.WeekByModel[0].Key);
            Assert.True(s.Extra.Enabled);
            Assert.Equal(1234.0, s.Extra.UsedCredits.Value);
            Assert.Equal(new DateTimeOffset(2026, 12, 6, 7, 0, 0, TimeSpan.Zero), s.Week.ResetsAt);
        }

        [Fact]
        public void ClampsPercent()
        {
            var l = new UsageLimit("five_hour", 140, null);
            Assert.Equal(100.0, l.Percent.Value);
            Assert.Null(new UsageLimit("x", null, null).Percent);
        }

        [Fact]
        public void LocalResetZeroesExactlyAtResetTime()
        {
            var s = Parse();
            var reset = s.Session.ResetsAt.Value;
            Assert.False(s.ApplyLocalResets(reset.AddMilliseconds(-1)));
            Assert.Equal(27.0, s.Session.Percent.Value);
            Assert.True(s.ApplyLocalResets(reset));
            Assert.Equal(0.0, s.Session.Percent.Value);
            Assert.Null(s.Session.ResetsAt);
            Assert.Equal(10.0, s.Week.Percent.Value);
        }

        [Fact]
        public void NextResetIsTheEarliestFutureOne()
        {
            var s = Parse();
            var now = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);
            Assert.Equal(s.Session.ResetsAt, s.NextReset(now));
            Assert.Equal(s.Week.ResetsAt, s.NextReset(s.Session.ResetsAt.Value));
        }

        [Fact]
        public void SessionProgress()
        {
            var s = Parse();
            var reset = s.Session.ResetsAt.Value;
            Assert.Equal(0.5, s.SessionProgress(reset.AddHours(-2.5)).Value, 6);
            Assert.Null(s.SessionProgress(reset.AddSeconds(1)));
        }

        [Fact]
        public void WeekClockRollsForward()
        {
            var remembered = new DateTimeOffset(2026, 11, 29, 7, 0, 0, TimeSpan.Zero);
            var now = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);
            var next = WeekClock.NextWeeklyReset(null, remembered, now);
            Assert.Equal(new DateTimeOffset(2026, 12, 13, 7, 0, 0, TimeSpan.Zero), next);
            Assert.Equal(1 - 151.0 / 168.0, WeekClock.Progress(next, now).Value, 6);
            Assert.Null(WeekClock.NextWeeklyReset(null, null, now));
        }
    }
}
