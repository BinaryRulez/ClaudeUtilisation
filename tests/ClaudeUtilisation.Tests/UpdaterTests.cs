using System;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Setup;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class UpdaterTests
    {
        [Theory]
        [InlineData("v1.2.3", "1.2.3")]
        [InlineData("1.4", "1.4.0")]
        [InlineData("v2.0.1-beta", "2.0.1")]
        public void ParsesTags(string tag, string expected)
        {
            Assert.Equal(Version.Parse(expected), Updater.ParseTag(tag));
        }

        [Fact]
        public void RejectsNonVersions()
        {
            Assert.Null(Updater.ParseTag("latest"));
            Assert.Null(Updater.ParseTag(null));
        }

        [Fact]
        public void FindsTheExeAsset()
        {
            var json = Json.ParseObject(@"{ ""tag_name"": ""v9.9.9"", ""html_url"": ""https://example/r"",
                ""assets"": [ { ""name"": ""install.ps1"", ""browser_download_url"": ""https://example/a"" },
                              { ""name"": ""ClaudeUtilisation.exe"", ""browser_download_url"": ""https://example/b"" } ] }");
            var r = Updater.ParseRelease(json);
            Assert.Equal(new Version(9, 9, 9), r.Version);
            Assert.Equal("https://example/b", r.ExeUrl);
            Assert.True(Updater.IsNewer(r));
        }
    }
}
