using System;
using System.IO;
using ClaudeUtilisation.Core;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class SettingsTests
    {
        [Fact]
        public void PersistsAndEncryptsTheSessionKey()
        {
            string path = Path.Combine(Path.GetTempPath(), "cu-test-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var s = Settings.Load(path);
                s.SessionKey = "sk-ant-sid01-secret";
                s.Language = "fr";
                Assert.DoesNotContain("secret", File.ReadAllText(path));

                var again = Settings.Load(path);
                Assert.Equal("sk-ant-sid01-secret", again.SessionKey);
                Assert.Equal("fr", again.Language);
                again.SessionKey = "";
                Assert.False(Settings.Load(path).HasSessionKey);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadsTheFormerPowerShellFormat()
        {
            string path = Path.Combine(Path.GetTempPath(), "cu-test-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                string hex = Settings.Dpapi.Protect("sk-legacy");
                File.WriteAllText(path, "﻿{\r\n    \"SessionKeyEnc\":  \"" + hex + "\",\r\n    \"WeeklyReset\":  \"2026-12-06T08:00:00.0000000+01:00\",\r\n    \"OrgId\":  \"x\"\r\n}");
                var s = Settings.Load(path);
                Assert.Equal("sk-legacy", s.SessionKey);
                Assert.Equal(new DateTimeOffset(2026, 12, 6, 7, 0, 0, TimeSpan.Zero), s.RememberedWeeklyReset);
                Assert.Equal("auto", s.Language);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
