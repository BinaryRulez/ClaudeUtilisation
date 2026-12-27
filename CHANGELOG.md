# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [1.3.0] - 2026-12-27

### Changed
- Updates work the same way as in the other BinaryRulez apps. When one is found, click the notification to install it.
- Too late to click? *Install update x.y.z* stays in the right-click menu, next to *Check for updates*.
- If the update has been withdrawn in the meantime, a message says so and the menu entry goes away.
- The notification about a new Claude desktop app can be clicked too.

## [1.2.0] - 2026-12-07

### Added
- macOS version: a native menu bar app (Swift, AppKit + WebKit, macOS 13+, Apple Silicon and Intel)
  with the same five-column icon, hover popup, refresh timings, languages, claude.ai sign-in, session
  key (stored in the Keychain), Claude Code fallback, self-update and Claude desktop app updates.
- One-line macOS install and update: `curl -fsSL …/install-mac.sh | bash`. Start at login, "Quit"
  removes it, "Uninstall" removes everything.
- Releases now ship `ClaudeUtilisation-macOS.zip` and `install-mac.sh` next to the Windows files.

## [1.1.0] - 2026-12-07

### Added
- Claude desktop app updates from the tray menu: the installed version (MSIX or legacy per-user install) is compared
  with the latest build published by Anthropic, shown in the popup, announced when a newer one is out, and installed
  in one click. Claude is closed during the update and reopened afterwards; Windows may ask for administrator approval.

## [1.0.0] - 2026-12-06

First public release, a C# rewrite of the former PowerShell script.

### Added
- Tray icon with five full-height columns: session time, session usage, separator, week usage, week time.
- Green → red usage gauges and light-blue time bars that fill up until each reset.
- Hover popup with every limit (session, week, per-model weekly limits, extra usage), countdowns to the second,
  refreshed every second while open (data every 5 seconds).
- Icon refreshed every 5 minutes and exactly at every reset.
- Data from claude.ai through a hidden WebView2 browser (passes claude.ai's bot protection), with a sign-in
  window, an optional pasted session key, and Claude Code credentials as a fallback.
- Single self-installing exe: per-user install without administrator rights, start with Windows,
  "Installed apps" entry, clean uninstall. "Quit" removes the autostart entry.
- One-line PowerShell install and update, and "Install update" from the tray menu.
- English and French interface, following the system language by default.
- Seamless upgrade from the PowerShell versions (settings, session key and sign-in are kept).
