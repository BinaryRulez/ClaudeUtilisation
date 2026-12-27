import AppKit
import ClaudeUtilisationCore

/// The menu bar application: icon, hover popup, menu and refresh scheduling (port of the Windows TrayApplication).
@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    /// Icon data refresh period; the icon also changes exactly at every reset.
    private let iconRefresh: TimeInterval = 5 * 60
    /// Data refresh period while the popup is open (the popup itself is redrawn every second).
    private let popupRefresh: TimeInterval = 5
    private let updateCheckPeriod: TimeInterval = 24 * 3600
    private let claudeDesktopCheckPeriod: TimeInterval = 6 * 3600

    private let settings = Settings()
    private lazy var service = UsageService(settings: settings)
    private var statusItem: NSStatusItem!
    private let menu = NSMenu()
    private let popup = DetailPopup()
    private var hover: HoverView!

    private var iconTimer: Timer?
    private var popupTimer: Timer?
    private var periodicTimer: Timer?

    private var t: Strings = .en
    private var usage: UsageSnapshot?
    private var lastFetch = Date.distantPast
    private var lastSuccess: Date?
    private var lastError: String?
    private var busy = false
    private var update: ReleaseInfo?
    private var updateAnnounced: AppVersion?
    private var installing = false
    private var claudeInstalled: ClaudeDesktopInstall?
    private var claudeLatest: ClaudeDesktopRelease?
    private var claudeLastCheck = Date.distantPast
    private var claudeAnnounced: String?
    private var claudeBusy = false
    private var hovering = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        t = Strings.resolve(settings.language)
        closeOtherInstances()
        Autostart.enable()
        Notifier.requestPermission()

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        menu.delegate = self
        statusItem.menu = menu
        if let button = statusItem.button {
            hover = HoverView(frame: button.bounds)
            hover.autoresizingMask = [.width, .height]
            hover.onEnter = { [weak self] in self?.hovering = true; self?.showPopup() }
            hover.onExit = { [weak self] in self?.hovering = false; self?.popup.hide() }
            button.addSubview(hover)
        }
        service.web.onSignInWindowClosed = { [weak self] in
            self?.lastFetch = .distantPast
            self?.kick(after: 0.3)
        }
        buildMenu()
        updateIcon()

        popupTimer = Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self] _ in Task { @MainActor in self?.onPopupTimer() } }
        periodicTimer = Timer.scheduledTimer(withTimeInterval: 3600, repeats: true) { [weak self] _ in
            Task { @MainActor in
                await self?.checkForUpdate(interactive: false)
                await self?.checkClaudeDesktop(interactive: false)
            }
        }
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didWakeNotification, object: nil, queue: .main) { [weak self] _ in
            // A reset may have happened during sleep: show it now.
            Task { @MainActor in self?.onIconTimer() }
        }
        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification, object: nil, queue: .main) { [weak self] _ in
            Task { @MainActor in self?.updateIcon() }
        }
        scheduleIconTimer()

        Task {
            try? await Task.sleep(nanoseconds: 400_000_000)
            let signedInOnce = await service.web.hasClaudeCookies()
            if !settings.hasSessionKey && !signedInOnce && ClaudeCodeSource.accessToken() == nil {
                Notifier.show(t.format(t.installedNotice, AppInfo.versionString))
                await service.web.showSignInWindow(version: AppInfo.versionString)
            } else {
                await refresh()
            }
            await checkForUpdate(interactive: false)
            await checkClaudeDesktop(interactive: false)
        }
    }

    /// A newly installed or updated copy replaces the one already running.
    private func closeOtherInstances() {
        let me = ProcessInfo.processInfo.processIdentifier
        for app in NSRunningApplication.runningApplications(withBundleIdentifier: AppInfo.bundleId) where app.processIdentifier != me {
            app.terminate()
        }
    }

    // MARK: Data

    @MainActor
    private func refresh() async {
        if busy || service.web.isSignInWindowVisible { return }
        busy = true
        do {
            let s = try await service.fetch(t)
            usage = s
            lastSuccess = Date()
            lastError = nil
            if let r = s.week?.resetsAt { settings.rememberedWeeklyReset = r }
        } catch {
            lastError = error.localizedDescription
            Log.error("Usage refresh failed", error)
        }
        busy = false
        lastFetch = Date()
        usage?.applyLocalResets(Date())
        updateIcon()
        if popup.isVisible { showPopup() }
        scheduleIconTimer()
    }

    private func weeklyReset(_ now: Date) -> Date? {
        WeekClock.nextWeeklyReset(fromApi: usage?.week?.resetsAt, remembered: settings.rememberedWeeklyReset, now: now)
    }

    private func updateIcon() {
        let now = Date()
        let state = IconState(hasData: usage != nil,
                              sessionPercent: usage?.session?.percent,
                              sessionTime: usage?.sessionProgress(now),
                              weekPercent: usage?.week?.percent,
                              weekTime: WeekClock.progress(weeklyReset(now), now: now))
        let scale = statusItem.button?.window?.backingScaleFactor ?? NSScreen.main?.backingScaleFactor ?? 2
        statusItem.button?.image = IconRenderer.image(state, scale: scale)
    }

    /// Next wake-up: in 5 minutes, or exactly at the next reset if it comes first.
    private func scheduleIconTimer() {
        let now = Date()
        var next = max(1, iconRefresh - now.timeIntervalSince(lastFetch))
        var reset = usage?.nextReset(now)
        if let w = weeklyReset(now), reset == nil || w < reset! { reset = w }
        if let r = reset { next = min(next, r.timeIntervalSince(now) + 0.2) }
        next = max(0.2, min(next, iconRefresh))
        iconTimer?.invalidate()
        iconTimer = Timer.scheduledTimer(withTimeInterval: next, repeats: false) { [weak self] _ in Task { @MainActor in self?.onIconTimer() } }
        iconTimer?.tolerance = 0.1
    }

    private func onIconTimer() {
        if let u = usage, u.applyLocalResets(Date()) {
            // A limit just reset: change the icon now, then confirm with the server shortly after.
            updateIcon()
            if popup.isVisible { showPopup() }
            kick(after: 5)
        }
        if Date().timeIntervalSince(lastFetch) >= iconRefresh {
            Task { await refresh() }
        } else {
            updateIcon()
            scheduleIconTimer()
        }
    }

    private func kick(after seconds: TimeInterval) {
        Task { @MainActor [weak self] in
            try? await Task.sleep(nanoseconds: UInt64(seconds * 1_000_000_000))
            await self?.refresh()
        }
    }

    // MARK: Popup

    private func showPopup() {
        guard hovering, let button = statusItem.button, let window = button.window else { return }
        var st = PopupState(appVersion: AppInfo.versionString)
        st.usage = usage
        st.weeklyReset = weeklyReset(Date())
        st.lastSuccess = lastSuccess
        st.lastError = lastError
        st.updateVersion = update?.version.description
        st.claudeDesktopVersion = claudeInstalled?.version.description
        if let i = claudeInstalled, let l = claudeLatest, l.version > i.version { st.claudeDesktopUpdate = l.version.description }
        let anchor = window.convertToScreen(button.convert(button.bounds, to: nil))
        popup.show(title: t.popupTitle, rows: PopupContent.build(st, now: Date(), t), below: anchor)
    }

    private func onPopupTimer() {
        guard popup.isVisible else { return }
        if let u = usage, u.applyLocalResets(Date()) { updateIcon(); kick(after: 5) }
        if Date().timeIntervalSince(lastFetch) >= popupRefresh && !busy {
            Task { await refresh() }
        } else {
            showPopup()
        }
    }

    // MARK: Menu

    func menuWillOpen(_ menu: NSMenu) {
        hovering = false
        popup.hide()
    }

    private func buildMenu() {
        menu.removeAllItems()
        add(t.menuRefresh) { [weak self] in Task { await self?.refresh() } }
        add(t.menuOpenUsagePage) { NSWorkspace.shared.open(URL(string: AppInfo.usagePageUrl)!) }
        add(t.menuSignIn) { [weak self] in Task { await self?.service.web.showSignInWindow(version: AppInfo.versionString) } }
        add(t.menuPasteKey) { [weak self] in self?.editSessionKey() }

        let language = NSMenuItem(title: t.menuLanguage, action: nil, keyEquivalent: "")
        let sub = NSMenu()
        for (title, value) in [(t.menuLanguageSystem, "auto"), ("English", "en"), ("Français", "fr")] {
            let item = ClosureMenuItem(title: title) { [weak self] in
                guard let self = self else { return }
                self.settings.language = value
                self.t = Strings.resolve(value)
                self.buildMenu()
            }
            item.state = settings.language.lowercased() == value ? .on : .off
            sub.addItem(item)
        }
        language.submenu = sub
        menu.addItem(language)

        menu.addItem(.separator())
        if let u = update {
            add(t.format(t.menuInstallUpdateFormat, u.version), bold: true, enabled: !installing) { [weak self] in Task { await self?.installUpdate() } }
        }
        add(t.menuCheckUpdates, enabled: !installing) { [weak self] in Task { await self?.checkForUpdate(interactive: true) } }
        if let i = claudeInstalled, let l = claudeLatest, l.version > i.version {
            add(t.format(t.menuClaudeDesktopUpdateFormat, i.version, l.version), bold: true, enabled: !claudeBusy) { [weak self] in
                Task { await self?.checkClaudeDesktop(interactive: true) }
            }
        } else {
            add(t.menuClaudeDesktopCheck, enabled: !claudeBusy) { [weak self] in Task { await self?.checkClaudeDesktop(interactive: true) } }
        }
        add(t.format(t.menuAbout, AppInfo.versionString)) { NSWorkspace.shared.open(URL(string: AppInfo.repoUrl)!) }
        add(t.menuUninstall) { [weak self] in self?.uninstall() }
        menu.addItem(.separator())
        add(t.menuQuit) {
            // "Quit" also removes the login item; launching the app again restores it.
            Autostart.disable()
            NSApp.terminate(nil)
        }
    }

    private func add(_ title: String, bold: Bool = false, enabled: Bool = true, _ action: @escaping () -> Void) {
        let item = ClosureMenuItem(title: title, action)
        if bold {
            item.attributedTitle = NSAttributedString(string: title, attributes: [.font: NSFont.boldSystemFont(ofSize: NSFont.systemFontSize)])
        }
        item.isEnabled = enabled
        menu.addItem(item)
    }

    private func editSessionKey() {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = t.keyDialogTitle
        alert.informativeText = t.keyDialogText
        let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 380, height: 24))
        field.stringValue = settings.sessionKey ?? ""
        field.placeholderString = "sk-ant-sid…"
        alert.accessoryView = field
        alert.addButton(withTitle: t.keyDialogSave)
        alert.addButton(withTitle: t.keyDialogCancel)
        alert.window.initialFirstResponder = field
        guard alert.runModal() == .alertFirstButtonReturn else { return }
        settings.sessionKey = field.stringValue
        service.web.resetSessionKey()
        lastFetch = .distantPast
        kick(after: 0.1)
    }

    private func uninstall() {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = AppInfo.name
        alert.informativeText = t.uninstallConfirm
        alert.alertStyle = .warning
        alert.addButton(withTitle: t.uninstallConfirmButton)
        alert.addButton(withTitle: t.cancel)
        guard alert.runModal() == .alertFirstButtonReturn else { return }
        Task { await Uninstaller.run(settings: settings, web: service.web) }
    }

    // MARK: Updates

    /// From the menu, or a click on the banner.
    @MainActor
    private func installUpdate() async {
        guard let offered = update, !installing else { return }
        installing = true
        buildMenu()
        do {
            Notifier.show(t.updateDownloading)
            // Looked up again: it may have been withdrawn, or replaced by a newer one.
            let latest = try await Updater.latest()
            guard Updater.isNewer(latest) else { throw Updater.Withdrawn() }
            update = latest
            try await Updater.install(latest)
        } catch is Updater.Withdrawn {
            withdrawn(offered)
        } catch {
            Log.error("Update failed", error)
            Notifier.show(t.format(t.updateFailed, error.localizedDescription))
        }
        installing = false
        buildMenu()
    }

    @MainActor
    private func withdrawn(_ release: ReleaseInfo) {
        update = nil
        Notifier.show(t.format(t.updateWithdrawnFormat, release.version))
    }

    @MainActor
    private func checkForUpdate(interactive: Bool) async {
        if installing { return }
        if !interactive, let last = settings.lastUpdateCheck, Date().timeIntervalSince(last) < updateCheckPeriod { return }
        let before = update
        do {
            let latest = try await Updater.latest()
            if Updater.isNewer(latest) {
                // Waiting: looked up again at the next start, so that it comes back to the menu.
                update = latest
                if interactive || updateAnnounced != latest.version {
                    updateAnnounced = latest.version
                    Notifier.show(t.updateClickToInstall, title: t.format(t.updateFoundFormat, latest.version)) { [weak self] in
                        Task { await self?.installUpdate() }
                    }
                }
            } else {
                settings.lastUpdateCheck = Date()
                update = nil
                if interactive {
                    if let b = before { withdrawn(b) } else { Notifier.show(t.format(t.upToDateFormat, AppInfo.versionString)) }
                }
            }
        } catch {
            Log.error("Update check failed", error)
            if let b = before, error is Updater.Withdrawn {
                update = nil
                if interactive { withdrawn(b) }
            } else if interactive {
                Notifier.show(t.format(t.updateCheckFailed, error is Updater.Withdrawn ? "HTTP 404" : error.localizedDescription))
            }
        }
        buildMenu()
    }

    // MARK: Claude desktop app

    @MainActor
    private func checkClaudeDesktop(interactive: Bool) async {
        if claudeBusy { return }
        if !interactive && Date().timeIntervalSince(claudeLastCheck) < claudeDesktopCheckPeriod { return }
        claudeLastCheck = Date()
        do {
            guard let installed = ClaudeDesktop.detect() else {
                claudeInstalled = nil
                claudeLatest = nil
                buildMenu()
                if interactive { Notifier.show(t.claudeDesktopNotInstalled) }
                return
            }
            claudeInstalled = installed
            let latest = try await ClaudeDesktop.latest()
            claudeLatest = latest
            buildMenu()
            if latest.version > installed.version {
                if interactive {
                    await updateClaudeDesktop(installed, latest)
                } else if claudeAnnounced != latest.version.description {
                    claudeAnnounced = latest.version.description
                    Notifier.show(t.format(t.claudeDesktopUpdateAvailableFormat, installed.version, latest.version)) { [weak self] in
                        Task { await self?.checkClaudeDesktop(interactive: true) }
                    }
                }
            } else if interactive {
                Notifier.show(t.format(t.claudeDesktopUpToDateFormat, installed.version))
            }
        } catch {
            Log.error("Claude desktop update check failed", error)
            if interactive { Notifier.show(t.format(t.claudeDesktopCheckFailed, error.localizedDescription)) }
        }
    }

    @MainActor
    private func updateClaudeDesktop(_ installed: ClaudeDesktopInstall, _ latest: ClaudeDesktopRelease) async {
        NSApp.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = AppInfo.name
        alert.informativeText = t.format(t.claudeDesktopConfirmFormat, installed.version, latest.version)
        alert.addButton(withTitle: t.claudeDesktopConfirmButton)
        alert.addButton(withTitle: t.cancel)
        guard alert.runModal() == .alertFirstButtonReturn else { return }

        claudeBusy = true
        buildMenu()
        defer {
            claudeBusy = false
            buildMenu()
        }
        do {
            Notifier.show(t.format(t.claudeDesktopDownloadingFormat, latest.version))
            try await ClaudeDesktop.update(installed, to: latest)
            claudeInstalled = ClaudeDesktop.detect()
            if let now = claudeInstalled, now.version < latest.version {
                throw AppError("installed version is still \(now.version)")
            }
            Notifier.show(t.format(t.claudeDesktopUpdatedFormat, latest.version))
            Log.info("Claude desktop app updated to \(latest.version)")
        } catch {
            Log.error("Claude desktop update failed", error)
            Notifier.show(t.format(t.claudeDesktopUpdateFailed, error.localizedDescription))
        }
    }
}

/// Transparent overlay on the menu bar button that reports hover without stealing clicks.
final class HoverView: NSView {
    var onEnter: (() -> Void)?
    var onExit: (() -> Void)?

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        trackingAreas.forEach(removeTrackingArea)
        addTrackingArea(NSTrackingArea(rect: .zero, options: [.mouseEnteredAndExited, .activeAlways, .inVisibleRect],
                                       owner: self, userInfo: nil))
    }

    override func mouseEntered(with event: NSEvent) { onEnter?() }
    override func mouseExited(with event: NSEvent) { onExit?() }
    override func hitTest(_ point: NSPoint) -> NSView? { nil }
}

/// NSMenuItem that runs a closure.
final class ClosureMenuItem: NSMenuItem {
    private let handler: () -> Void

    init(title: String, _ handler: @escaping () -> Void) {
        self.handler = handler
        super.init(title: title, action: #selector(run), keyEquivalent: "")
        target = self
    }

    required init(coder: NSCoder) { fatalError("not used") }

    @objc private func run() { handler() }
}
