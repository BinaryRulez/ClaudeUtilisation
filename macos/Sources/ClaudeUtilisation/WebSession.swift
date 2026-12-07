import AppKit
import WebKit
import ClaudeUtilisationCore

/// Talks to claude.ai through a hidden WKWebView (Safari's engine), so requests come from a real
/// browser and pass claude.ai's bot protection. The same web view backs the visible sign-in
/// window, so signing in there is remembered (persistent website data store).
@MainActor
final class WebSession: NSObject, NSWindowDelegate {
    private static let apiPage = URL(string: "https://claude.ai/api/organizations")!
    private static let loginPage = URL(string: "https://claude.ai/login")!

    private static let usageScript = """
    async function get(url) {
      const r = await fetch(url, { credentials: 'include', headers: { accept: 'application/json' } });
      if (r.ok) { return await r.json(); }
      if (r.headers.get('cf-mitigated') === 'challenge') { throw 'CLOUDFLARE'; }
      throw 'HTTP ' + r.status;
    }
    function has(o, c) { return (o.capabilities || []).indexOf(c) >= 0; }
    try {
      const list = window.__cuOrg ? [window.__cuOrg] : await get('/api/organizations');
      const o = list.filter(function (x) { return has(x, 'claude_max') || has(x, 'claude_pro'); })[0]
             || list.filter(function (x) { return has(x, 'chat'); })[0] || list[0];
      if (!o) { throw 'NO_ORG'; }
      window.__cuOrg = o;
      const u = await get('/api/organizations/' + o.uuid + '/usage');
      return JSON.stringify({ s: 'ok', org: o.name, data: u });
    } catch (e) {
      window.__cuOrg = null;
      return JSON.stringify({ s: 'err', e: String(e) });
    }
    """

    private let sessionKeyProvider: () -> String?
    private let webView: WKWebView
    /// Off-screen host window: WebKit throttles web views that are in no window.
    private let hostWindow: NSWindow
    private var signInWindow: NSWindow?
    private var pageReady = false
    private var injectedKey: String?

    var onSignInWindowClosed: (() -> Void)?
    var strings: Strings = .en

    init(sessionKeyProvider: @escaping () -> String?) {
        self.sessionKeyProvider = sessionKeyProvider
        let config = WKWebViewConfiguration()
        config.websiteDataStore = .default()
        webView = WKWebView(frame: NSRect(x: 0, y: 0, width: 1000, height: 760), configuration: config)
        hostWindow = NSWindow(contentRect: NSRect(x: -20000, y: -20000, width: 1000, height: 760),
                              styleMask: [.borderless], backing: .buffered, defer: false)
        hostWindow.isReleasedWhenClosed = false
        hostWindow.contentView = webView
        super.init()
    }

    var isSignInWindowVisible: Bool { signInWindow?.isVisible ?? false }

    func fetch() async throws -> UsageSnapshot {
        let t = strings
        await injectSessionKey()
        if !pageReady { try await loadApiPage() }
        pageReady = false

        let raw = try await withTimeout(seconds: 20, message: t.errTimeout) { [webView] in
            try await webView.callAsyncJavaScript(WebSession.usageScript, arguments: [:], in: nil, contentWorld: .page)
        }
        guard let text = raw as? String, let msg = try? JSONSerialization.jsonObject(with: Data(text.utf8)) as? [String: Any] else {
            throw AppError("claude.ai: unexpected answer")
        }
        if msg["s"] as? String == "ok" {
            pageReady = true // the page stays loaded: next calls need no navigation
            guard let data = msg["data"] as? [String: Any] else { throw AppError("Empty usage data.") }
            let s = UsageSnapshot.from(json: data)
            s.source = t.sourceClaudeAi
            s.organizationName = msg["org"] as? String
            return s
        }
        let e = msg["e"] as? String ?? ""
        switch e {
        case "CLOUDFLARE": throw AppError(t.errCloudflare)
        case "NO_ORG": throw AppError(t.errNoOrganization)
        case "HTTP 401", "HTTP 403": throw AppError(t.errNotSignedIn)
        default: throw AppError("claude.ai: " + e)
        }
    }

    func showSignInWindow(version: String) async {
        await injectSessionKey()
        pageReady = false
        let t = strings
        if signInWindow == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 1000, height: 800),
                             styleMask: [.titled, .closable, .resizable, .miniaturizable], backing: .buffered, defer: false)
            w.isReleasedWhenClosed = false
            w.delegate = self
            signInWindow = w
        }
        guard let w = signInWindow else { return }
        w.title = t.format(t.signInWindowTitle, version)

        let banner = NSTextField(wrappingLabelWithString: t.signInBanner)
        banner.drawsBackground = true
        banner.backgroundColor = NSColor(srgbRed: 1, green: 0.957, blue: 0.784, alpha: 1)
        banner.textColor = .black
        let stack = NSStackView()
        stack.orientation = .vertical
        stack.spacing = 0
        stack.alignment = .leading
        webView.removeFromSuperview()
        stack.addArrangedSubview(banner)
        stack.addArrangedSubview(webView)
        banner.widthAnchor.constraint(equalTo: stack.widthAnchor).isActive = true
        webView.widthAnchor.constraint(equalTo: stack.widthAnchor).isActive = true
        w.contentView = stack
        w.center()
        NSApp.activate(ignoringOtherApps: true)
        w.makeKeyAndOrderFront(nil)
        webView.load(URLRequest(url: WebSession.loginPage))
    }

    func windowWillClose(_ notification: Notification) {
        guard (notification.object as? NSWindow) === signInWindow else { return }
        webView.removeFromSuperview()
        webView.translatesAutoresizingMaskIntoConstraints = true
        webView.frame = NSRect(x: 0, y: 0, width: 1000, height: 760)
        hostWindow.contentView = webView
        pageReady = false
        onSignInWindowClosed?()
    }

    /// Forces the session key to be re-injected (after the user changed it).
    func resetSessionKey() {
        injectedKey = nil
        pageReady = false
    }

    /// Deletes cookies and site data (uninstall).
    func eraseWebsiteData() async {
        let store = WKWebsiteDataStore.default()
        await store.removeData(ofTypes: WKWebsiteDataStore.allWebsiteDataTypes(), modifiedSince: .distantPast)
    }

    /// True when a claude.ai session cookie exists (signed in once).
    func hasClaudeCookies() async -> Bool {
        let cookies = await webView.configuration.websiteDataStore.httpCookieStore.allCookies()
        return cookies.contains { $0.domain.hasSuffix("claude.ai") && $0.name == "sessionKey" }
    }

    private func injectSessionKey() async {
        guard let key = sessionKeyProvider(), !key.isEmpty, key != injectedKey else { return }
        let props: [HTTPCookiePropertyKey: Any] = [
            .name: "sessionKey", .value: key, .domain: ".claude.ai", .path: "/", .secure: "TRUE",
            .expires: Date().addingTimeInterval(365 * 86400),
        ]
        if let cookie = HTTPCookie(properties: props) {
            await webView.configuration.websiteDataStore.httpCookieStore.setCookie(cookie)
        }
        injectedKey = key
        pageReady = false
    }

    /// Loads a light claude.ai JSON page; a bot-protection check may be solved on the way.
    private func loadApiPage() async throws {
        webView.load(URLRequest(url: WebSession.apiPage))
        let deadline = Date().addingTimeInterval(45)
        try await Task.sleep(nanoseconds: 300_000_000)
        while true {
            if !webView.isLoading,
               let state = try? await webView.evaluateJavaScript("document.readyState + '|' + document.contentType") as? String,
               state.hasPrefix("complete|"), state.contains("json") {
                break
            }
            if Date() > deadline { throw AppError(strings.errCloudflare) }
            try await Task.sleep(nanoseconds: 400_000_000)
        }
        pageReady = true
    }
}

/// Runs `body`, failing with `message` after `seconds`.
func withTimeout<T>(seconds: Double, message: String, _ body: @escaping () async throws -> T) async throws -> T {
    try await withThrowingTaskGroup(of: T.self) { group in
        group.addTask { try await body() }
        group.addTask {
            try await Task.sleep(nanoseconds: UInt64(seconds * 1_000_000_000))
            throw AppError(message)
        }
        let result = try await group.next()!
        group.cancelAll()
        return result
    }
}
