using System;
using System.IO;
using ClaudeUtilisation.Setup;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class ClaudeDesktopTests
    {
        [Fact]
        public void ParsesTheLatestDownloadLink()
        {
            var r = ClaudeDesktop.ParseReleaseUrl(
                "https://downloads.claude.ai/releases/win32/x64/18.35363.2/Claude-46c892d3651cef29a7cebafbbdd8b13e91f4be30.msix");
            Assert.Equal(new Version(18, 35363, 2), r.Version);
            Assert.Equal("https://downloads.claude.ai/releases/win32/x64/18.35363.2/Claude-46c892d3651cef29a7cebafbbdd8b13e91f4be30.exe", r.ExeUrl);
        }

        [Theory]
        [InlineData("https://evil.example/releases/win32/x64/18.1.2/Claude.msix")]
        [InlineData("https://downloads.claude.ai/releases/win32/x64/latest/Claude.msix")]
        [InlineData("http://downloads.claude.ai/releases/win32/x64/18.1.2/Claude.msix")]
        [InlineData(null)]
        public void RejectsOtherLinks(string url)
        {
            Assert.Null(ClaudeDesktop.ParseReleaseUrl(url));
        }

        [Fact]
        public void ParsesGetAppxPackageOutput()
        {
            var i = ClaudeDesktop.ParseAppxLine("\r\n18.35363.2.0|Arm64\r\n");
            Assert.Equal(ClaudeDesktopKind.Msix, i.Kind);
            Assert.Equal(new Version(18, 35363, 2), i.Version);
            Assert.Equal("arm64", i.Architecture);
            Assert.Null(ClaudeDesktop.ParseAppxLine(""));
            Assert.Null(ClaudeDesktop.ParseAppxLine("garbage"));
        }

        [Fact]
        public void ComparesFourPartMsixVersionsWithThreePartReleases()
        {
            var installed = new ClaudeDesktopInstall { Kind = ClaudeDesktopKind.Msix, Version = ClaudeDesktop.Normalize("18.35363.2.0") };
            var same = new ClaudeDesktopRelease { Version = ClaudeDesktop.Normalize("18.35363.2") };
            var newer = new ClaudeDesktopRelease { Version = ClaudeDesktop.Normalize("18.35400.0") };
            Assert.False(ClaudeDesktop.IsNewer(installed, same));
            Assert.True(ClaudeDesktop.IsNewer(installed, newer));
            Assert.False(ClaudeDesktop.IsNewer(new ClaudeDesktopInstall { Kind = ClaudeDesktopKind.None }, newer));
        }

        [Fact]
        public void FindsTheNewestSquirrelVersion()
        {
            string root = Path.Combine(Path.GetTempPath(), "cu-squirrel-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "app-0.9.3"));
                Directory.CreateDirectory(Path.Combine(root, "app-0.10.1"));
                File.WriteAllText(Path.Combine(root, "Update.exe"), "");
                var i = ClaudeDesktop.DetectSquirrel(root);
                Assert.Equal(ClaudeDesktopKind.Squirrel, i.Kind);
                Assert.Equal(new Version(0, 10, 1), i.Version);
                Assert.Null(ClaudeDesktop.DetectSquirrel(Path.Combine(root, "missing")));
            }
            finally { Directory.Delete(root, true); }
        }
    }
}
