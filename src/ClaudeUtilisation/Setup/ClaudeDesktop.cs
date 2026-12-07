using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Setup
{
    internal enum ClaudeDesktopKind { None, Msix, Squirrel }

    /// <summary>The Claude desktop app as installed on this PC.</summary>
    internal sealed class ClaudeDesktopInstall
    {
        public ClaudeDesktopKind Kind;
        public Version Version;
        public string Architecture; // "x64" or "arm64"
    }

    /// <summary>The newest Claude desktop build published by Anthropic.</summary>
    internal sealed class ClaudeDesktopRelease
    {
        public Version Version;
        public string MsixUrl;
        public string ExeUrl;
    }

    /// <summary>
    /// Detects the Claude desktop app, finds its latest version and installs it.
    /// MSIX installs (the default since 2026) are updated with Add-AppxPackage; legacy per-user
    /// (Squirrel) installs are updated by running the official setup exe silently.
    /// </summary>
    internal static class ClaudeDesktop
    {
        public const string PackageName = "Claude";
        public const string PublisherId = "pzs8sxrjxfjjc";
        private const string DownloadHost = "downloads.claude.ai";

        /// <summary>Anthropic's documented "latest MSIX" endpoint: it answers with a redirect to the versioned file.</summary>
        internal static string LatestRedirectUrl(string arch) =>
            "https://claude.ai/api/desktop/win32/" + arch + "/msix/latest/redirect";

        private static readonly HttpClient NoRedirectClient = CreateNoRedirectClient();

        private static HttpClient CreateNoRedirectClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = true })
            {
                Timeout = TimeSpan.FromSeconds(20),
            };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.Name + "/" + AppInfo.VersionString);
            return c;
        }

        private static readonly HttpClient DownloadClient = CreateDownloadClient();

        private static HttpClient CreateDownloadClient()
        {
            var c = new HttpClient(new HttpClientHandler { UseProxy = true }) { Timeout = TimeSpan.FromMinutes(30) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.Name + "/" + AppInfo.VersionString);
            return c;
        }

        public static string MachineArchitecture
        {
            get
            {
                // RuntimeInformation reports the emulated architecture for x64 apps on ARM; the env var does not lie.
                string native = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432")
                                ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE");
                if (string.Equals(native, "ARM64", StringComparison.OrdinalIgnoreCase)) return "arm64";
                return RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";
            }
        }

        // ---- Installed version -------------------------------------------------

        private static string SquirrelDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AnthropicClaude");

        public static async Task<ClaudeDesktopInstall> DetectAsync()
        {
            var msix = await DetectMsixAsync().ConfigureAwait(true);
            if (msix != null) return msix;
            var squirrel = DetectSquirrel(SquirrelDir);
            if (squirrel != null) return squirrel;
            return new ClaudeDesktopInstall { Kind = ClaudeDesktopKind.None, Architecture = MachineArchitecture };
        }

        private static async Task<ClaudeDesktopInstall> DetectMsixAsync()
        {
            const string script =
                "$p = Get-AppxPackage -Name '" + PackageName + "' | Where-Object { $_.PublisherId -eq '" + PublisherId + "' } |" +
                " Sort-Object Version -Descending | Select-Object -First 1;" +
                " if ($p) { '{0}|{1}' -f $p.Version, $p.Architecture }";
            var result = await RunPowerShellAsync(script, elevated: false, waitForExit: true).ConfigureAwait(true);
            return ParseAppxLine(result.Output);
        }

        /// <summary>"18.35363.2.0|X64" → MSIX install 18.35363.2 (x64); null when empty or malformed.</summary>
        internal static ClaudeDesktopInstall ParseAppxLine(string output)
        {
            string line = (output ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim()).LastOrDefault(l => l.Contains("|"));
            if (line == null) return null;
            var parts = line.Split('|');
            var v = Normalize(parts[0]);
            if (v == null) return null;
            string arch = parts.Length > 1 && parts[1].Trim().Equals("Arm64", StringComparison.OrdinalIgnoreCase) ? "arm64" : "x64";
            return new ClaudeDesktopInstall { Kind = ClaudeDesktopKind.Msix, Version = v, Architecture = arch };
        }

        /// <summary>Squirrel keeps one "app-X.Y.Z" folder per installed version.</summary>
        internal static ClaudeDesktopInstall DetectSquirrel(string root)
        {
            if (!Directory.Exists(root) || !File.Exists(Path.Combine(root, "Update.exe"))) return null;
            Version best = null;
            foreach (var dir in Directory.GetDirectories(root, "app-*"))
            {
                var v = Normalize(Path.GetFileName(dir).Substring(4));
                if (v != null && (best == null || v > best)) best = v;
            }
            if (best == null) return null;
            return new ClaudeDesktopInstall { Kind = ClaudeDesktopKind.Squirrel, Version = best, Architecture = MachineArchitecture };
        }

        // ---- Latest version ----------------------------------------------------

        public static async Task<ClaudeDesktopRelease> GetLatestAsync(string arch)
        {
            using (var resp = await NoRedirectClient.GetAsync(LatestRedirectUrl(arch), HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(true))
            {
                var location = resp.Headers.Location;
                if (location == null)
                    throw new InvalidOperationException("claude.ai: HTTP " + (int)resp.StatusCode + " without a download link.");
                if (!location.IsAbsoluteUri) location = new Uri(new Uri(LatestRedirectUrl(arch)), location);
                var release = ParseReleaseUrl(location.AbsoluteUri);
                if (release == null) throw new InvalidOperationException("Unexpected download link: " + location.AbsoluteUri);
                return release;
            }
        }

        private static readonly Regex ReleaseUrl = new Regex(
            @"^https://downloads\.claude\.ai/releases/win32/(?:x64|arm64)/(?<v>\d+(?:\.\d+){1,3})/[^/?#]+\.msix$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>https://downloads.claude.ai/releases/win32/x64/18.35363.2/Claude-….msix → version and both installers.</summary>
        internal static ClaudeDesktopRelease ParseReleaseUrl(string url)
        {
            var m = ReleaseUrl.Match(url ?? "");
            if (!m.Success) return null;
            var v = Normalize(m.Groups["v"].Value);
            if (v == null) return null;
            return new ClaudeDesktopRelease
            {
                Version = v,
                MsixUrl = url,
                ExeUrl = url.Substring(0, url.Length - ".msix".Length) + ".exe",
            };
        }

        /// <summary>Compares on three parts: MSIX reports "18.35363.2.0", the download link "18.35363.2".</summary>
        internal static Version Normalize(string text)
        {
            if (!Version.TryParse((text ?? "").Trim(), out var v)) return null;
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }

        public static bool IsNewer(ClaudeDesktopInstall installed, ClaudeDesktopRelease latest) =>
            installed != null && installed.Kind != ClaudeDesktopKind.None && installed.Version != null
            && latest?.Version != null && latest.Version > installed.Version;

        // ---- Install -----------------------------------------------------------

        /// <summary>
        /// Downloads the latest build and installs it over the current one. Claude is closed during the
        /// update and started again afterwards if it was running.
        /// </summary>
        public static async Task UpdateAsync(ClaudeDesktopInstall installed, ClaudeDesktopRelease release)
        {
            bool squirrel = installed.Kind == ClaudeDesktopKind.Squirrel;
            string url = squirrel ? release.ExeUrl : release.MsixUrl;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
                || !string.Equals(uri.Host, DownloadHost, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to download from " + url);

            string dir = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-ClaudeDesktop");
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir)) { try { File.Delete(old); } catch { } }
            string file = Path.Combine(dir, "Claude-" + release.Version.ToString(3) + (squirrel ? ".exe" : ".msix"));
            using (var resp = await DownloadClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(true))
            {
                resp.EnsureSuccessStatusCode();
                using (var f = File.Create(file)) await resp.Content.CopyToAsync(f).ConfigureAwait(true);
            }

            if (squirrel)
            {
                // The official per-user setup updates in place without administrator rights and restarts Claude.
                await Task.Run(() =>
                {
                    using (var p = Process.Start(new ProcessStartInfo(file, "--silent") { UseShellExecute = false }))
                        p.WaitForExit();
                }).ConfigureAwait(true);
                return;
            }

            string script = MsixInstallScript(file);
            var result = await RunPowerShellAsync(script, elevated: false, waitForExit: true).ConfigureAwait(true);
            if (result.ExitCode == 0) return;
            Log.Info("Claude desktop update without elevation failed (" + result.ExitCode + "): " + result.Output.Trim());

            // The MSIX registers a Windows service for Cowork, so updating it can require administrator rights.
            var elevated = await RunPowerShellAsync(script, elevated: true, waitForExit: true).ConfigureAwait(true);
            if (elevated.ExitCode != 0)
                throw new InvalidOperationException(elevated.ExitCode == -1
                    ? elevated.Output
                    : FirstLine(result.Output) ?? ("PowerShell exit code " + elevated.ExitCode));
        }

        private static string MsixInstallScript(string msixPath)
        {
            string path = msixPath.Replace("'", "''");
            return string.Join("\n",
                "$ErrorActionPreference = 'Stop'",
                "try {",
                "  $pkg = Get-AppxPackage -Name '" + PackageName + "' | Where-Object { $_.PublisherId -eq '" + PublisherId + "' } | Select-Object -First 1",
                "  $wasRunning = $false",
                "  if ($pkg) { $wasRunning = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($pkg.InstallLocation, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0 }",
                "  Add-AppxPackage -Path '" + path + "' -ForceApplicationShutdown -ForceUpdateFromAnyVersion",
                "  if ($wasRunning) {",
                "    $new = Get-AppxPackage -Name '" + PackageName + "' | Where-Object { $_.PublisherId -eq '" + PublisherId + "' } | Select-Object -First 1",
                "    $appId = @((Get-AppxPackageManifest $new).Package.Applications.Application)[0].Id",
                "    Start-Process ('shell:AppsFolder\\' + $new.PackageFamilyName + '!' + $appId)",
                "  }",
                "  exit 0",
                "} catch { Write-Output $_.Exception.Message; exit 1 }");
        }

        // ---- PowerShell ----------------------------------------------------------

        private sealed class PsResult
        {
            public int ExitCode;
            public string Output = "";
        }

        private static Task<PsResult> RunPowerShellAsync(string script, bool elevated, bool waitForExit)
        {
            return Task.Run(() =>
            {
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                string args = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
                var psi = new ProcessStartInfo("powershell.exe", args) { CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
                if (elevated)
                {
                    // "runas" needs the shell, so output cannot be captured: the exit code says whether it worked.
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                }
                else
                {
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.StandardOutputEncoding = Encoding.UTF8;
                }
                var result = new PsResult();
                try
                {
                    using (var p = Process.Start(psi))
                    {
                        if (!elevated)
                        {
                            var err = p.StandardError.ReadToEndAsync();
                            result.Output = p.StandardOutput.ReadToEnd() + err.Result;
                        }
                        if (waitForExit) p.WaitForExit();
                        result.ExitCode = p.ExitCode;
                    }
                }
                catch (System.ComponentModel.Win32Exception ex) when (elevated && ex.NativeErrorCode == 1223)
                {
                    result.ExitCode = -1;
                    result.Output = L.T.ClaudeDesktopElevationCancelled;
                }
                return result;
            });
        }

        private static string FirstLine(string text) =>
            (text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
    }
}
