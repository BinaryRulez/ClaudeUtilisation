using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Data;
using ClaudeUtilisation.Setup;
using Timer = System.Windows.Forms.Timer;

namespace ClaudeUtilisation.UI
{
    /// <summary>
    /// The notification-area application: icon, hover popup, context menu and refresh scheduling.
    /// </summary>
    internal sealed class TrayApplication : ApplicationContext
    {
        /// <summary>Icon data refresh period; the icon also changes exactly at every reset.</summary>
        private static readonly TimeSpan IconRefresh = TimeSpan.FromMinutes(5);
        /// <summary>Data refresh period while the popup is open (the popup itself is redrawn every second).</summary>
        private static readonly TimeSpan PopupRefresh = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan UpdateCheckPeriod = TimeSpan.FromHours(24);
        /// <summary>The Claude desktop app checks for updates every 4 hours; we look a bit less often.</summary>
        private static readonly TimeSpan ClaudeDesktopCheckPeriod = TimeSpan.FromHours(6);

        private readonly Settings _settings;
        private readonly UsageService _service;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly DetailPopup _popup = new DetailPopup();
        private readonly TrayIconRenderer _renderer = new TrayIconRenderer();
        private readonly EventWaitHandle _quitEvent;
        private readonly Timer _iconTimer = new Timer();
        private readonly Timer _popupTimer = new Timer { Interval = 1000 };
        private readonly Timer _hoverTimer = new Timer { Interval = 120 };
        private readonly Timer _kickTimer = new Timer();
        private readonly Timer _updateTimer = new Timer { Interval = 60 * 60 * 1000 };

        private UsageSnapshot _usage;
        private DateTime _lastFetch = DateTime.MinValue;
        private DateTime? _lastSuccess;
        private string _lastError;
        private bool _busy;
        private bool _exiting;
        private DateTime _lastHover = DateTime.MinValue;
        private Point _hoverPos;
        private ReleaseInfo _update;
        private bool _updateAnnounced;
        private ClaudeDesktopInstall _claudeInstalled;
        private ClaudeDesktopRelease _claudeLatest;
        private DateTime _claudeLastCheck = DateTime.MinValue;
        private string _claudeAnnounced;
        private bool _claudeBusy;

        public TrayApplication(Settings settings, string startupNotice)
        {
            _settings = settings;
            _service = new UsageService(settings);
            _service.Web.SignInWindowClosed += (s, e) => { _lastFetch = DateTime.MinValue; Kick(300); };

            // The installer sets this event to close us cleanly before replacing the exe.
            _quitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, AppInfo.QuitEventName);
            _quitEvent.Reset();

            Autostart.Enable(AppInfo.InstalledExe);

            _tray = new NotifyIcon { Text = "", ContextMenuStrip = _menu };
            _tray.MouseMove += OnTrayMouseMove;
            _tray.MouseDown += (s, e) => _popup.Hide();
            _tray.MouseClick += OnTrayMouseClick;
            _menu.Opening += (s, e) => _popup.Hide();
            BuildMenu();

            _iconTimer.Tick += OnIconTimer;
            _popupTimer.Tick += OnPopupTimer;
            _hoverTimer.Tick += OnHoverTimer;
            _kickTimer.Tick += async (s, e) => { _kickTimer.Stop(); await RefreshAsync(); };
            _updateTimer.Tick += async (s, e) =>
            {
                await CheckForUpdateAsync(false);
                await CheckClaudeDesktopAsync(false);
            };

            UpdateIcon();
            _tray.Visible = true;
            _hoverTimer.Start();
            _popupTimer.Start();
            _updateTimer.Start();
            ScheduleIconTimer();

            if (startupNotice != null) _tray.ShowBalloonTip(5000, AppInfo.Name, startupNotice, ToolTipIcon.Info);

            var start = new Timer { Interval = 400 };
            start.Tick += async (s, e) =>
            {
                start.Stop();
                start.Dispose();
                bool neverConfigured = !_settings.HasSessionKey && ClaudeCodeSource.TryGetAccessToken() == null
                                       && !Directory.Exists(AppInfo.WebViewDataDir);
                if (neverConfigured) await ShowSignInAsync();
                else await RefreshAsync();
                await CheckForUpdateAsync(false);
                await CheckClaudeDesktopAsync(false);
            };
            start.Start();
        }

        // ---- Data ------------------------------------------------------------

        private async Task RefreshAsync()
        {
            if (_busy || _exiting || _service.Web.IsSignInWindowVisible) return;
            _busy = true;
            try
            {
                var snapshot = await _service.FetchAsync();
                _usage = snapshot;
                _lastSuccess = DateTime.Now;
                _lastError = null;
                if (snapshot.Week?.ResetsAt != null) _settings.RememberedWeeklyReset = snapshot.Week.ResetsAt;
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                Log.Error("Usage refresh failed", ex);
            }
            finally
            {
                _busy = false;
                _lastFetch = DateTime.Now;
            }
            if (_exiting) return;
            _usage?.ApplyLocalResets(DateTimeOffset.Now);
            UpdateIcon();
            if (_popup.Visible) ShowPopup();
            ScheduleIconTimer();
        }

        private DateTimeOffset? WeeklyReset(DateTimeOffset now) =>
            WeekClock.NextWeeklyReset(_usage?.Week?.ResetsAt, _settings.RememberedWeeklyReset, now);

        private void UpdateIcon()
        {
            var now = DateTimeOffset.Now;
            var state = new IconState
            {
                HasData = _usage != null,
                SessionPercent = _usage?.Session?.Percent,
                SessionTime = _usage?.SessionProgress(now),
                WeekPercent = _usage?.Week?.Percent,
                WeekTime = WeekClock.Progress(WeeklyReset(now), now),
            };
            try { _tray.Icon = _renderer.Render(state); }
            catch (Exception ex) { Log.Error("Icon rendering failed", ex); }
        }

        /// <summary>Next wake-up: in 5 minutes, or exactly at the next reset if it comes first.</summary>
        private void ScheduleIconTimer()
        {
            var now = DateTimeOffset.Now;
            double next = Math.Max(1000, (IconRefresh - (DateTime.Now - _lastFetch)).TotalMilliseconds);
            DateTimeOffset? reset = _usage?.NextReset(now);
            var weekly = WeeklyReset(now);
            if (weekly.HasValue && (!reset.HasValue || weekly.Value < reset.Value)) reset = weekly;
            if (reset.HasValue) next = Math.Min(next, (reset.Value - now).TotalMilliseconds + 200);
            next = Math.Max(200, Math.Min(next, IconRefresh.TotalMilliseconds));
            _iconTimer.Stop();
            _iconTimer.Interval = (int)next;
            _iconTimer.Start();
        }

        private async void OnIconTimer(object sender, EventArgs e)
        {
            _iconTimer.Stop();
            try
            {
                if (_usage != null && _usage.ApplyLocalResets(DateTimeOffset.Now))
                {
                    // A limit just reset: change the icon now, then confirm with the server shortly after.
                    UpdateIcon();
                    if (_popup.Visible) ShowPopup();
                    Kick(5000);
                }
                if (DateTime.Now - _lastFetch >= IconRefresh) await RefreshAsync();
                else UpdateIcon();
            }
            catch (Exception ex) { Log.Error("Icon timer", ex); }
            if (!_exiting) ScheduleIconTimer();
        }

        private void Kick(int delayMs)
        {
            _kickTimer.Stop();
            _kickTimer.Interval = Math.Max(1, delayMs);
            _kickTimer.Start();
        }

        // ---- Popup -----------------------------------------------------------

        private void ShowPopup()
        {
            var state = new PopupState
            {
                Usage = _usage,
                WeeklyReset = WeeklyReset(DateTimeOffset.Now),
                LastSuccess = _lastSuccess,
                LastError = _lastError,
                UpdateVersion = Updater.IsNewer(_update) ? _update.Version.ToString(3) : null,
                ClaudeDesktopVersion = _claudeInstalled?.Kind != ClaudeDesktopKind.None ? _claudeInstalled?.Version?.ToString(3) : null,
                ClaudeDesktopUpdate = ClaudeDesktop.IsNewer(_claudeInstalled, _claudeLatest) ? _claudeLatest.Version.ToString(3) : null,
            };
            _popup.ShowNearCursor(L.T.PopupTitle, PopupContent.Build(state, DateTimeOffset.Now, L.T));
        }

        private async void OnPopupTimer(object sender, EventArgs e)
        {
            if (!_popup.Visible) return;
            try
            {
                if (_usage != null && _usage.ApplyLocalResets(DateTimeOffset.Now)) { UpdateIcon(); Kick(5000); }
                if (DateTime.Now - _lastFetch >= PopupRefresh && !_busy) await RefreshAsync();
                else ShowPopup();
            }
            catch (Exception ex) { Log.Error("Popup timer", ex); }
        }

        private void OnTrayMouseMove(object sender, MouseEventArgs e)
        {
            _lastHover = DateTime.Now;
            _hoverPos = Cursor.Position;
            if (!_popup.Visible && !_menu.Visible) ShowPopup();
        }

        private async void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            await RefreshAsync();
            _lastHover = DateTime.Now;
            _hoverPos = Cursor.Position;
            ShowPopup();
        }

        /// <summary>Hides the popup once the cursor leaves the icon; also watches the installer's quit signal.</summary>
        private void OnHoverTimer(object sender, EventArgs e)
        {
            if (_quitEvent.WaitOne(0))
            {
                ExitApplication();
                return;
            }
            if (!_popup.Visible) return;
            var c = Cursor.Position;
            bool moved = Math.Abs(c.X - _hoverPos.X) > 2 || Math.Abs(c.Y - _hoverPos.Y) > 2;
            if (moved && (DateTime.Now - _lastHover).TotalMilliseconds > 250) _popup.Hide();
        }

        // ---- Menu ------------------------------------------------------------

        private void BuildMenu()
        {
            var t = L.T;
            _menu.Items.Clear();
            _menu.Items.Add(t.MenuRefresh, null, async (s, e) => await RefreshAsync());
            _menu.Items.Add(t.MenuOpenUsagePage, null, (s, e) => OpenUrl(AppInfo.UsagePageUrl));
            _menu.Items.Add(t.MenuSignIn, null, async (s, e) => await ShowSignInAsync());
            _menu.Items.Add(t.MenuPasteKey, null, (s, e) => EditSessionKey());

            var language = new ToolStripMenuItem(t.MenuLanguage);
            language.DropDownItems.Add(LanguageItem(t.MenuLanguageSystem, "auto"));
            language.DropDownItems.Add(LanguageItem("English", "en"));
            language.DropDownItems.Add(LanguageItem("Français", "fr"));
            _menu.Items.Add(language);

            _menu.Items.Add(new ToolStripSeparator());
            string updateText = Updater.IsNewer(_update)
                ? string.Format(t.Culture, t.MenuInstallUpdateFormat, _update.Version.ToString(3))
                : t.MenuCheckUpdates;
            var updateItem = new ToolStripMenuItem(updateText, null, async (s, e) => await OnUpdateMenuAsync());
            if (Updater.IsNewer(_update)) updateItem.Font = new Font(updateItem.Font, FontStyle.Bold);
            _menu.Items.Add(updateItem);

            bool claudeNewer = ClaudeDesktop.IsNewer(_claudeInstalled, _claudeLatest);
            string claudeText = claudeNewer
                ? string.Format(t.Culture, t.MenuClaudeDesktopUpdateFormat, _claudeInstalled.Version.ToString(3), _claudeLatest.Version.ToString(3))
                : t.MenuClaudeDesktopCheck;
            var claudeItem = new ToolStripMenuItem(claudeText, null, async (s, e) => await OnClaudeDesktopMenuAsync()) { Enabled = !_claudeBusy };
            if (claudeNewer) claudeItem.Font = new Font(claudeItem.Font, FontStyle.Bold);
            _menu.Items.Add(claudeItem);
            _menu.Items.Add(string.Format(t.Culture, t.MenuAbout, AppInfo.VersionString), null, (s, e) => OpenUrl(AppInfo.RepoUrl));
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(t.MenuQuit, null, (s, e) =>
            {
                // "Quit" also removes the autostart entry; launching the app again restores it.
                Autostart.Disable();
                ExitApplication();
            });
        }

        private ToolStripMenuItem LanguageItem(string text, string value)
        {
            var item = new ToolStripMenuItem(text)
            {
                Checked = string.Equals(_settings.Language, value, StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (s, e) =>
            {
                _settings.Language = value;
                L.Apply(value);
                BuildMenu();
                UpdateIcon();
            };
            return item;
        }

        private async Task ShowSignInAsync()
        {
            try
            {
                _popup.Hide();
                await _service.Web.ShowSignInWindowAsync();
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                Log.Error("Sign-in window", ex);
                _tray.ShowBalloonTip(5000, AppInfo.Name, ex.Message, ToolTipIcon.Warning);
            }
        }

        private void EditSessionKey()
        {
            _popup.Hide();
            using (var dlg = new SessionKeyDialog(_settings.SessionKey))
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                _settings.SessionKey = dlg.Key;
            }
            _service.Web.ResetSessionKey();
            _lastFetch = DateTime.MinValue;
            Kick(100);
        }

        // ---- Updates ---------------------------------------------------------

        private async Task OnUpdateMenuAsync()
        {
            if (Updater.IsNewer(_update))
            {
                try
                {
                    _tray.ShowBalloonTip(3000, AppInfo.Name, L.T.UpdateDownloading, ToolTipIcon.Info);
                    await Updater.DownloadAndInstallAsync(_update);
                    // The downloaded installer signals this instance to quit, then restarts the new version.
                }
                catch (Exception ex)
                {
                    Log.Error("Update failed", ex);
                    _tray.ShowBalloonTip(5000, AppInfo.Name, string.Format(L.T.Culture, L.T.UpdateFailed, ex.Message), ToolTipIcon.Error);
                }
                return;
            }
            await CheckForUpdateAsync(true);
        }

        private async Task CheckForUpdateAsync(bool interactive)
        {
            if (!interactive && _settings.LastUpdateCheck.HasValue
                && DateTimeOffset.Now - _settings.LastUpdateCheck.Value < UpdateCheckPeriod)
                return;
            try
            {
                var latest = await Updater.GetLatestAsync();
                _settings.LastUpdateCheck = DateTimeOffset.Now;
                if (Updater.IsNewer(latest))
                {
                    _update = latest;
                    BuildMenu();
                    if (interactive || !_updateAnnounced)
                    {
                        _updateAnnounced = true;
                        _tray.ShowBalloonTip(5000, AppInfo.Name,
                            string.Format(L.T.Culture, L.T.UpdateAvailableFormat, latest.Version.ToString(3)), ToolTipIcon.Info);
                    }
                }
                else if (interactive)
                {
                    _tray.ShowBalloonTip(3000, AppInfo.Name,
                        string.Format(L.T.Culture, L.T.UpToDateFormat, AppInfo.VersionString), ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Update check failed", ex);
                if (interactive)
                    _tray.ShowBalloonTip(5000, AppInfo.Name, string.Format(L.T.Culture, L.T.UpdateCheckFailed, ex.Message), ToolTipIcon.Warning);
            }
        }

        // ---- Claude desktop app ----------------------------------------------

        private async Task CheckClaudeDesktopAsync(bool interactive)
        {
            if (_claudeBusy) return;
            if (!interactive && DateTime.Now - _claudeLastCheck < ClaudeDesktopCheckPeriod) return;
            _claudeLastCheck = DateTime.Now;
            try
            {
                _claudeInstalled = await ClaudeDesktop.DetectAsync();
                if (_claudeInstalled.Kind == ClaudeDesktopKind.None)
                {
                    _claudeLatest = null;
                    if (interactive) _tray.ShowBalloonTip(4000, AppInfo.Name, L.T.ClaudeDesktopNotInstalled, ToolTipIcon.Info);
                    return;
                }
                _claudeLatest = await ClaudeDesktop.GetLatestAsync(_claudeInstalled.Architecture);
                BuildMenu();
                var t = L.T;
                string installed = _claudeInstalled.Version.ToString(3);
                if (ClaudeDesktop.IsNewer(_claudeInstalled, _claudeLatest))
                {
                    string latest = _claudeLatest.Version.ToString(3);
                    if (interactive)
                    {
                        await UpdateClaudeDesktopAsync();
                    }
                    else if (_claudeAnnounced != latest)
                    {
                        _claudeAnnounced = latest;
                        _tray.ShowBalloonTip(5000, AppInfo.Name,
                            string.Format(t.Culture, t.ClaudeDesktopUpdateAvailableFormat, installed, latest), ToolTipIcon.Info);
                    }
                }
                else if (interactive)
                {
                    _tray.ShowBalloonTip(3000, AppInfo.Name, string.Format(t.Culture, t.ClaudeDesktopUpToDateFormat, installed), ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Claude desktop update check failed", ex);
                if (interactive)
                    _tray.ShowBalloonTip(5000, AppInfo.Name, string.Format(L.T.Culture, L.T.ClaudeDesktopCheckFailed, ex.Message), ToolTipIcon.Warning);
            }
        }

        private async Task OnClaudeDesktopMenuAsync()
        {
            if (_claudeBusy)
            {
                _tray.ShowBalloonTip(3000, AppInfo.Name, L.T.ClaudeDesktopBusy, ToolTipIcon.Info);
                return;
            }
            // Always look again first: Claude may have updated itself since the last check.
            await CheckClaudeDesktopAsync(true);
        }

        private async Task UpdateClaudeDesktopAsync()
        {
            var t = L.T;
            var installed = _claudeInstalled;
            var latest = _claudeLatest;
            _popup.Hide();
            var answer = MessageBox.Show(
                string.Format(t.Culture, t.ClaudeDesktopConfirmFormat, installed.Version.ToString(3), latest.Version.ToString(3)),
                AppInfo.Name, MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (answer != DialogResult.OK) return;

            _claudeBusy = true;
            BuildMenu();
            try
            {
                _tray.ShowBalloonTip(4000, AppInfo.Name,
                    string.Format(t.Culture, t.ClaudeDesktopDownloadingFormat, latest.Version.ToString(3)), ToolTipIcon.Info);
                await ClaudeDesktop.UpdateAsync(installed, latest);
                _claudeInstalled = await ClaudeDesktop.DetectAsync();
                if (ClaudeDesktop.IsNewer(_claudeInstalled, latest))
                    throw new InvalidOperationException("installed version is still " + (_claudeInstalled.Version?.ToString(3) ?? "?"));
                _tray.ShowBalloonTip(5000, AppInfo.Name,
                    string.Format(t.Culture, t.ClaudeDesktopUpdatedFormat, latest.Version.ToString(3)), ToolTipIcon.Info);
                Log.Info("Claude desktop app updated to " + latest.Version.ToString(3));
            }
            catch (Exception ex)
            {
                Log.Error("Claude desktop update failed", ex);
                _tray.ShowBalloonTip(6000, AppInfo.Name, string.Format(t.Culture, t.ClaudeDesktopUpdateFailed, ex.Message), ToolTipIcon.Error);
            }
            finally
            {
                _claudeBusy = false;
                if (!_exiting) BuildMenu();
            }
        }

        // ---- Lifetime --------------------------------------------------------

        private static void OpenUrl(string url)
        {
            try { Process.Start(url); }
            catch (Exception ex) { Log.Error("Could not open " + url, ex); }
        }

        private void ExitApplication()
        {
            if (_exiting) return;
            _exiting = true;
            foreach (var timer in new[] { _iconTimer, _popupTimer, _hoverTimer, _kickTimer, _updateTimer }) timer.Stop();
            _popup.Hide();
            _tray.Visible = false;
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var timer in new[] { _iconTimer, _popupTimer, _hoverTimer, _kickTimer, _updateTimer }) timer.Dispose();
                _tray.Dispose();
                _popup.Dispose();
                _menu.Dispose();
                _renderer.Dispose();
                _service.Dispose();
                _quitEvent.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
