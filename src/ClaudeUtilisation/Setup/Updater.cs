using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Data;

namespace ClaudeUtilisation.Setup
{
    internal sealed class ReleaseInfo
    {
        public Version Version { get; set; }
        public string ExeUrl { get; set; }
        public string PageUrl { get; set; }
    }

    /// <summary>Checks GitHub releases and installs a newer version in place.</summary>
    internal static class Updater
    {
        private const string LatestReleaseApi =
            "https://api.github.com/repos/" + AppInfo.RepoOwner + "/" + AppInfo.RepoName + "/releases/latest";

        public static async Task<ReleaseInfo> GetLatestAsync()
        {
            var json = await Http.GetJsonAsync(LatestReleaseApi, new Dictionary<string, string>
            {
                ["Accept"] = "application/vnd.github+json",
                ["X-GitHub-Api-Version"] = "2022-11-28",
            }).ConfigureAwait(true);
            return ParseRelease(json);
        }

        internal static ReleaseInfo ParseRelease(Dictionary<string, object> json)
        {
            var version = ParseTag(json.GetString("tag_name"));
            if (version == null) return null;
            string exeUrl = null;
            if (json.TryGetValue("assets", out var a) && a is List<object> assets)
            {
                foreach (var item in assets)
                {
                    var asset = item as Dictionary<string, object>;
                    if (string.Equals(asset.GetString("name"), AppInfo.ReleaseAssetName, StringComparison.OrdinalIgnoreCase))
                        exeUrl = asset.GetString("browser_download_url");
                }
            }
            return new ReleaseInfo { Version = version, ExeUrl = exeUrl, PageUrl = json.GetString("html_url") };
        }

        /// <summary>"v1.2.3" or "1.2.3" → 1.2.3; null when not a version.</summary>
        internal static Version ParseTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            tag = tag.Trim().TrimStart('v', 'V');
            int dash = tag.IndexOf('-');
            if (dash >= 0) tag = tag.Substring(0, dash);
            if (!Version.TryParse(tag, out var v)) return null;
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }

        public static bool IsNewer(ReleaseInfo release) => release?.Version != null && release.Version > AppInfo.Version;

        /// <summary>Downloads the release exe and runs it as an updater; it closes this instance and restarts.</summary>
        public static async Task DownloadAndInstallAsync(ReleaseInfo release)
        {
            if (string.IsNullOrEmpty(release?.ExeUrl)) throw new InvalidOperationException("No " + AppInfo.ReleaseAssetName + " in the release.");
            string target = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-" + release.Version.ToString(3) + ".exe");
            using (var resp = await Http.Client.GetAsync(release.ExeUrl).ConfigureAwait(true))
            {
                resp.EnsureSuccessStatusCode();
                using (var f = File.Create(target)) await resp.Content.CopyToAsync(f).ConfigureAwait(true);
            }
            Process.Start(new ProcessStartInfo(target, "--install --update") { UseShellExecute = false });
        }
    }
}
