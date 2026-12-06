using System;
using System.Drawing;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Setup;
using ClaudeUtilisation.UI;

namespace ClaudeUtilisation
{
    /// <summary>Command-line options. Without options, the exe installs itself unless it is the installed copy.</summary>
    internal sealed class Options
    {
        public bool Install, Uninstall, Quiet, Update, Installed, Updated;
        public string SelfTestDir;

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant().TrimStart('-', '/'))
                {
                    case "install": o.Install = true; break;
                    case "uninstall": o.Uninstall = true; break;
                    case "quiet": case "silent": case "s": o.Quiet = true; break;
                    case "update": o.Update = true; break;
                    case "installed": o.Installed = true; break;
                    case "updated": o.Updated = true; break;
                    case "self-test": o.SelfTestDir = i + 1 < args.Length ? args[++i] : "."; break;
                }
            }
            return o;
        }
    }

    internal static class Program
    {
        public static Icon AppIcon { get; private set; }

        [STAThread]
        private static int Main(string[] args)
        {
            LibLoader.Register();
            Log.FilePath = AppInfo.LogFile;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var options = Options.Parse(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { AppIcon = Icon.ExtractAssociatedIcon(AppInfo.CurrentExe); }
            catch { AppIcon = SystemIcons.Application; }

            try
            {
                if (options.SelfTestDir != null) return SelfTest.Run(options.SelfTestDir);

                var settings = Settings.Load(AppInfo.SettingsFile);
                L.Apply(settings.Language);

                if (options.Uninstall) return Installer.Uninstall(options.Quiet);
                if (options.Install || !AppInfo.IsRunningInstalledCopy)
                    return Installer.Install(options.Quiet, launch: true, isUpdate: options.Update);

                using (var mutex = new Mutex(true, AppInfo.MutexName, out bool createdNew))
                {
                    if (!createdNew) return 0; // already running
                    string notice = options.Installed ? string.Format(L.T.Culture, L.T.InstalledBalloonFormat, AppInfo.VersionString)
                        : options.Updated ? string.Format(L.T.Culture, L.T.UpdatedBalloonFormat, AppInfo.VersionString)
                        : null;
                    using (var app = new TrayApplication(settings, notice)) Application.Run(app);
                    GC.KeepAlive(mutex);
                }
                return 0;
            }
            catch (Exception ex)
            {
                Log.Error("Fatal error", ex);
                if (!options.Quiet && options.SelfTestDir == null)
                    MessageBox.Show(string.Format(L.T.Culture, L.T.InstallFailedFormat, ex.Message), AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
