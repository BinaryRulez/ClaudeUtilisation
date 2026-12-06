using System;
using System.Globalization;
using ClaudeUtilisation.Core;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class FormattingTests
    {
        [Fact]
        public void SpansAreSecondPrecise()
        {
            Assert.Equal("4 j 09 h 12 min 05 s", Formatting.Span(new TimeSpan(4, 9, 12, 5), Strings.Fr));
            Assert.Equal("4 d 09 h 12 min 05 s", Formatting.Span(new TimeSpan(4, 9, 12, 5), Strings.En));
            Assert.Equal("3 h 40 min 07 s", Formatting.Span(new TimeSpan(3, 40, 7), Strings.Fr));
            Assert.Equal("12 min 05 s", Formatting.Span(new TimeSpan(0, 12, 5), Strings.En));
            Assert.Equal("7 s", Formatting.Span(TimeSpan.FromSeconds(7.9), Strings.En));
            Assert.Equal("0 s", Formatting.Span(TimeSpan.FromSeconds(-3), Strings.En));
        }

        [Fact]
        public void RelativeDays()
        {
            var now = new DateTime(2026, 12, 6, 22, 0, 0, DateTimeKind.Local);
            var tomorrow = new DateTimeOffset(new DateTime(2026, 12, 7, 2, 10, 0, DateTimeKind.Local));
            Assert.Equal("demain à 02:10:00", Formatting.When(tomorrow, now, Strings.Fr));
            Assert.Equal("tomorrow at 02:10:00", Formatting.When(tomorrow, now, Strings.En));
            var today = new DateTimeOffset(new DateTime(2026, 12, 6, 23, 5, 9, DateTimeKind.Local));
            Assert.Equal("aujourd'hui à 23:05:09", Formatting.When(today, now, Strings.Fr));
        }

        [Fact]
        public void LanguageFollowsSystemByDefault()
        {
            Assert.Same(Strings.Fr, L.Resolve("auto", CultureInfo.GetCultureInfo("fr-CA")));
            Assert.Same(Strings.En, L.Resolve("auto", CultureInfo.GetCultureInfo("de-DE")));
            Assert.Same(Strings.En, L.Resolve("en", CultureInfo.GetCultureInfo("fr-FR")));
            Assert.Same(Strings.Fr, L.Resolve("fr", CultureInfo.GetCultureInfo("en-US")));
        }

        [Fact]
        public void AllStringsAreTranslated()
        {
            foreach (var f in typeof(Strings).GetFields())
            {
                if (f.FieldType != typeof(string)) continue;
                Assert.False(string.IsNullOrEmpty((string)f.GetValue(Strings.En)), "EN " + f.Name);
                Assert.False(string.IsNullOrEmpty((string)f.GetValue(Strings.Fr)), "FR " + f.Name);
            }
        }
    }
}
