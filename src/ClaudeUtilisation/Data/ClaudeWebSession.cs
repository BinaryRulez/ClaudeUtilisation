using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Setup;
using ClaudeUtilisation.UI;

namespace ClaudeUtilisation.Data
{
    /// <summary>
    /// Talks to claude.ai through a hidden WebView2 (the Edge engine), so requests come from a real
    /// browser and pass claude.ai's bot protection. The same browser profile backs the visible
    /// sign-in window, so signing in there is remembered.
    /// </summary>
    internal sealed class ClaudeWebSession : IDisposable
    {
        private const string ApiPage = "https://claude.ai/api/organizations";
        private const string LoginPage = "https://claude.ai/login";

        private const string UsageScript = @"(function () {
  var id = '__ID__';
  function send(o) { o.id = id; window.chrome.webview.postMessage(JSON.stringify(o)); }
  function get(url) {
    return fetch(url, { credentials: 'include', headers: { accept: 'application/json' } }).then(function (r) {
      if (r.ok) { return r.json(); }
      if (r.headers.get('cf-mitigated') === 'challenge') { throw 'CLOUDFLARE'; }
      throw 'HTTP ' + r.status;
    });
  }
  function has(o, c) { return (o.capabilities || []).indexOf(c) >= 0; }
  var orgs = window.__cuOrg ? Promise.resolve([window.__cuOrg]) : get('/api/organizations');
  orgs.then(function (list) {
    var o = list.filter(function (x) { return has(x, 'claude_max') || has(x, 'claude_pro'); })[0]
         || list.filter(function (x) { return has(x, 'chat'); })[0] || list[0];
    if (!o) { throw 'NO_ORG'; }
    window.__cuOrg = o;
    return get('/api/organizations/' + o.uuid + '/usage').then(function (u) { send({ s: 'ok', org: o.name, data: u }); });
  }).catch(function (e) { window.__cuOrg = null; send({ s: 'err', e: String(e) }); });
  return 1;
})()";

        private static bool _loaderConfigured;

        private readonly Func<string> _sessionKeyProvider;
        private Form _form;
        private Label _banner;
        private WebView2 _view;
        private bool _pageReady;
        private string _injectedKey;
        private string _pendingId;
        private TaskCompletionSource<string> _pending;
        private TaskCompletionSource<bool> _navigation;

        public ClaudeWebSession(Func<string> sessionKeyProvider)
        {
            _sessionKeyProvider = sessionKeyProvider;
        }

        public event EventHandler SignInWindowClosed;

        public bool IsSignInWindowVisible => _form != null && _form.Visible;

        public async Task<UsageSnapshot> FetchAsync()
        {
            await EnsureReadyAsync();
            InjectSessionKey();
            if (!_pageReady) await LoadApiPageAsync();
            _pageReady = false;

            _pendingId = Guid.NewGuid().ToString("N");
            _pending = new TaskCompletionSource<string>();
            var pending = _pending.Task;
            await _view.CoreWebView2.ExecuteScriptAsync(UsageScript.Replace("__ID__", _pendingId));
            if (await Task.WhenAny(pending, Task.Delay(20000)) != pending) throw new TimeoutException(L.T.ErrTimeout);

            var msg = Json.ParseObject(pending.Result);
            if (msg.GetString("s") == "ok")
            {
                _pageReady = true; // the page stays loaded: next calls need no navigation
                var snapshot = UsageSnapshot.FromJson(msg.GetObject("data") ?? throw new FormatException("Empty usage data."));
                snapshot.Source = L.T.SourceClaudeAi;
                snapshot.OrganizationName = msg.GetString("org");
                return snapshot;
            }

            string error = msg.GetString("e") ?? "";
            if (error == "CLOUDFLARE") throw new InvalidOperationException(L.T.ErrCloudflare);
            if (error == "NO_ORG") throw new InvalidOperationException(L.T.ErrNoOrganization);
            if (error == "HTTP 401" || error == "HTTP 403") throw new InvalidOperationException(L.T.ErrNotSignedIn);
            throw new InvalidOperationException("claude.ai: " + error);
        }

        public async Task ShowSignInWindowAsync()
        {
            await EnsureReadyAsync();
            InjectSessionKey();
            _pageReady = false;
            _form.Text = string.Format(L.T.Culture, L.T.SignInWindowTitle, AppInfo.VersionString);
            _banner.Text = L.T.SignInBanner;
            _form.Show();
            _form.Activate();
            _view.CoreWebView2.Navigate(LoginPage);
        }

        /// <summary>Forces the session key to be re-injected (after the user changed it).</summary>
        public void ResetSessionKey()
        {
            _injectedKey = null;
            _pageReady = false;
        }

        private async Task EnsureReadyAsync()
        {
            if (_view?.CoreWebView2 != null) return;

            LibLoader.EnsureExtracted();
            if (!_loaderConfigured)
            {
                CoreWebView2Environment.SetLoaderDllFolderPath(LibLoader.Directory);
                _loaderConfigured = true;
            }
            if (_form == null) CreateForm();

            _view?.Dispose();
            _view = new WebView2
            {
                Dock = DockStyle.Fill,
                CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = AppInfo.WebViewDataDir },
            };
            _form.Controls.Add(_view);
            _view.BringToFront();
            // Window handles are needed even while the form stays hidden.
            var formHandle = _form.Handle;
            var viewHandle = _view.Handle;

            try
            {
                var init = _view.EnsureCoreWebView2Async(null);
                if (await Task.WhenAny(init, Task.Delay(40000)) != init) throw new TimeoutException("WebView2");
                await init;
            }
            catch (WebView2RuntimeNotFoundException)
            {
                throw new InvalidOperationException(L.T.ErrWebView2Missing);
            }
            catch (Exception ex) when (!(ex is InvalidOperationException))
            {
                throw new InvalidOperationException(string.Format(L.T.Culture, L.T.ErrWebView2Start, ex.Message), ex);
            }

            _view.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            _view.CoreWebView2.NavigationCompleted += (s, e) => _navigation?.TrySetResult(e.IsSuccess);
            _injectedKey = null;
            _pageReady = false;
        }

        private void CreateForm()
        {
            float scale = Dpi.Scale;
            _form = new Form
            {
                Size = new Size((int)(1000 * scale), (int)(800 * scale)),
                StartPosition = FormStartPosition.CenterScreen,
                ShowInTaskbar = true,
                Icon = Program.AppIcon,
            };
            _banner = new Label
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = (int)(34 * scale),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding((int)(10 * scale), 0, 0, 0),
                BackColor = Color.FromArgb(255, 244, 200),
                Font = new Font("Segoe UI", 9.5f),
            };
            _form.Controls.Add(_banner);
            _form.FormClosing += (s, e) =>
            {
                if (e.CloseReason != CloseReason.UserClosing) return;
                e.Cancel = true;
                _form.Hide();
                _pageReady = false;
                SignInWindowClosed?.Invoke(this, EventArgs.Empty);
            };
        }

        private void InjectSessionKey()
        {
            string key = _sessionKeyProvider();
            if (string.IsNullOrEmpty(key) || key == _injectedKey) return;
            var cookies = _view.CoreWebView2.CookieManager;
            var cookie = cookies.CreateCookie("sessionKey", key, ".claude.ai", "/");
            cookie.IsSecure = true;
            cookie.IsHttpOnly = true;
            cookies.AddOrUpdateCookie(cookie);
            _injectedKey = key;
            _pageReady = false;
        }

        /// <summary>Loads a light claude.ai JSON page; a bot-protection check may be solved on the way.</summary>
        private async Task LoadApiPageAsync()
        {
            _navigation = new TaskCompletionSource<bool>();
            var navigated = _navigation.Task;
            _view.CoreWebView2.Navigate(ApiPage);
            var deadline = DateTime.UtcNow.AddSeconds(45);
            if (await Task.WhenAny(navigated, Task.Delay(30000)) != navigated) throw new TimeoutException(L.T.ErrTimeout);

            while (true)
            {
                string state = null;
                try { state = Json.Parse(await _view.CoreWebView2.ExecuteScriptAsync("document.readyState + '|' + document.contentType")) as string; }
                catch (Exception) { /* navigation in progress */ }
                if (state != null && state.StartsWith("complete|", StringComparison.Ordinal) && state.Contains("json")) break;
                if (DateTime.UtcNow > deadline) throw new InvalidOperationException(L.T.ErrCloudflare);
                await Task.Delay(400);
            }
            _pageReady = true;
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string text;
            try { text = e.TryGetWebMessageAsString(); }
            catch (ArgumentException) { return; }
            try
            {
                if (Json.ParseObject(text).GetString("id") == _pendingId) _pending?.TrySetResult(text);
            }
            catch (FormatException) { /* not ours */ }
        }

        public void Dispose()
        {
            _view?.Dispose();
            _form?.Dispose();
        }
    }
}
