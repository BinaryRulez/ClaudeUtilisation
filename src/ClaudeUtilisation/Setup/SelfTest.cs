using System;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Web.WebView2.Core;
using ClaudeUtilisation.UI;

namespace ClaudeUtilisation.Setup
{
    /// <summary>
    /// "--self-test DIR": run by CI on the published exe. Checks that the embedded WebView2 libraries
    /// extract and load, and renders sample icons. Writes self-test.txt and PNGs into DIR. Exit code 0 = OK.
    /// </summary>
    internal static class SelfTest
    {
        public static int Run(string dir)
        {
            dir = Path.GetFullPath(dir);
            Directory.CreateDirectory(dir);
            var report = new StringBuilder();
            report.AppendLine("ClaudeUtilisation " + AppInfo.VersionString + " self-test");
            int failures = 0;

            try
            {
                LibLoader.Directory = Path.Combine(dir, "lib");
                LibLoader.EnsureExtracted();
                report.AppendLine("OK   embedded libraries extracted (" + LibLoader.ProcessArchitectureFolder + ")");
                report.AppendLine("OK   WebView2 runtime: " + ProbeWebView2());
            }
            catch (Exception ex)
            {
                failures++;
                report.AppendLine("FAIL WebView2 libraries: " + ex);
            }

            try
            {
                foreach (int size in new[] { 16, 20, 24, 32 })
                {
                    var state = new IconState { HasData = true, SessionPercent = 55, SessionTime = 0.6, WeekPercent = 80, WeekTime = 0.5 };
                    using (var bmp = TrayIconRenderer.Draw(size, size, state))
                        bmp.Save(Path.Combine(dir, "icon-" + size + ".png"), ImageFormat.Png);
                }
                report.AppendLine("OK   icons rendered");
            }
            catch (Exception ex)
            {
                failures++;
                report.AppendLine("FAIL icon rendering: " + ex);
            }

            // Claude desktop app: informational only (network and installed apps vary on CI runners),
            // but proves the PowerShell detection and Anthropic's "latest" endpoint parse end to end.
            try
            {
                var installed = ClaudeDesktop.DetectAsync().GetAwaiter().GetResult();
                report.AppendLine("INFO Claude desktop installed: " + installed.Kind + " " + installed.Version + " (" + installed.Architecture + ")");
                var latest = ClaudeDesktop.GetLatestAsync(installed.Architecture).GetAwaiter().GetResult();
                report.AppendLine("INFO Claude desktop latest: " + latest.Version + " " + latest.MsixUrl);
            }
            catch (Exception ex)
            {
                report.AppendLine("WARN Claude desktop check: " + ex.Message);
            }

            report.AppendLine(failures == 0 ? "PASSED" : "FAILED (" + failures + ")");
            File.WriteAllText(Path.Combine(dir, "self-test.txt"), report.ToString());
            return failures == 0 ? 0 : 1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string ProbeWebView2()
        {
            CoreWebView2Environment.SetLoaderDllFolderPath(LibLoader.Directory);
            try
            {
                return CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "(none)";
            }
            catch (WebView2RuntimeNotFoundException)
            {
                return "not installed on this machine (loader OK)";
            }
        }
    }
}
