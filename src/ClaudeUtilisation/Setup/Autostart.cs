using Microsoft.Win32;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Setup
{
    /// <summary>Start with the Windows session via HKCU\...\Run (no admin rights needed).</summary>
    internal static class Autostart
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static void Enable(string exePath)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                    k?.SetValue(AppInfo.Name, "\"" + exePath + "\"");
            }
            catch (System.Exception ex) { Log.Error("Could not enable autostart", ex); }
        }

        public static void Disable()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    k?.DeleteValue(AppInfo.Name, false);
                    k?.DeleteValue("ClaudeUsageTray", false); // very first PowerShell version
                }
            }
            catch (System.Exception ex) { Log.Error("Could not disable autostart", ex); }
        }
    }
}
