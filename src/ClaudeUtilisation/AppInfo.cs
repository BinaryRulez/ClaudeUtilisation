using System;
using System.IO;
using System.Reflection;

namespace ClaudeUtilisation
{
    /// <summary>Names, version and well-known paths of the application.</summary>
    internal static class AppInfo
    {
        public const string Name = "ClaudeUtilisation";
        public const string Publisher = "BinaryRulez";
        public const string RepoOwner = "BinaryRulez";
        public const string RepoName = "ClaudeUtilisation";
        public const string RepoUrl = "https://github.com/" + RepoOwner + "/" + RepoName;
        public const string ReleaseAssetName = Name + ".exe";
        public const string UsagePageUrl = "https://claude.ai/settings/usage";

        /// <summary>Kernel object names, shared with the former PowerShell version so it is replaced cleanly too.</summary>
        public const string MutexName = @"Local\" + Name;
        public const string QuitEventName = @"Local\" + Name + "-Quit";

        public static Version Version
        {
            get
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
            }
        }

        public static string VersionString => Version.ToString(3);

        private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>Per-user program folder: %LOCALAPPDATA%\Programs\ClaudeUtilisation.</summary>
        public static string InstallDir => Path.Combine(LocalAppData, "Programs", Name);
        public static string InstalledExe => Path.Combine(InstallDir, Name + ".exe");
        public static string LibDir => Path.Combine(InstallDir, "lib");

        /// <summary>Per-user data folder: %LOCALAPPDATA%\ClaudeUtilisation (settings, log, browser profile).</summary>
        public static string DataDir => Path.Combine(LocalAppData, Name);
        public static string SettingsFile => Path.Combine(DataDir, "config.json");
        public static string LogFile => Path.Combine(DataDir, "error.log");
        public static string WebViewDataDir => Path.Combine(DataDir, "WebView2Data");

        public static string StartMenuShortcut =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

        public static string CurrentExe => Assembly.GetExecutingAssembly().Location;

        public static bool IsRunningInstalledCopy =>
            string.Equals(Path.GetFullPath(CurrentExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);
    }
}
