# ClaudeUtilisation

[![Build](https://github.com/BinaryRulez/ClaudeUtilisation/actions/workflows/build.yml/badge.svg)](https://github.com/BinaryRulez/ClaudeUtilisation/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/BinaryRulez/ClaudeUtilisation)](https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A small **Windows tray** and **macOS menu bar** utility that shows your **Claude usage limits** at a glance: the current
5-hour session and the weekly limit, plus how far you are from each reset.

![Tray icon in four situations: early session, mid-week, session used up, week used up](docs/icon-states.png)

## The icon

Five full-height columns, left to right:

| Column | Width | Shows |
|---|---|---|
| Light blue on navy | 20 % | Time elapsed in the current session: full just before it resets, empty right after |
| Green → red gauge | rest | Session usage (5-hour window) |
| Black separator | 2 px | — |
| Green → red gauge | rest | Weekly usage (all models) |
| Light blue on navy | 20 % | Time elapsed in the current week |

The gauges use a gradient that spans the whole bar: the bottom is always green and the top always
red, so a half-full bar stops at yellow.

The icon is refreshed every 5 minutes, and **exactly at every reset** so it never shows a stale
limit.

## The popup

Rest the mouse on the icon to see every detail: each limit with its percentage, the exact reset
time and a countdown to the second, per-model weekly limits, extra usage, the data's age and any
error. While the popup is open it is redrawn every second and the data is refreshed every 5 seconds.

Left click refreshes immediately. Right click opens the menu: refresh, open the claude.ai usage
page, sign in, paste a session key, language, check for / install updates, update the Claude app, quit.

## Install on macOS

Requires macOS 13 Ventura or later (Apple Silicon or Intel). No administrator password needed.
In Terminal:

```bash
curl -fsSL https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest/download/install-mac.sh | bash
```

The script installs `ClaudeUtilisation.app` into `~/Applications`, replaces a running copy and starts
it. The icon appears in the menu bar: hover it for the details, click it for the menu. It starts
with your session (a login item in `~/Library/LaunchAgents`); *Quit* removes that, *Uninstall
ClaudeUtilisation…* removes the app, its settings, its Keychain entry and its sign-in. Updates come
from the menu (*Install update*) or by running the command again.

The Mac app has the same icon, popup, timings, languages and Claude-app updates as the Windows one.
It reads claude.ai through Safari's engine (WebKit). The session key, if you paste one, is kept in
the macOS Keychain. The app is ad-hoc signed but not notarized: installed with the command above it
opens normally; if you download the zip with a browser instead, right-click the app › *Open* the
first time. The Claude desktop app is updated with Anthropic's signed installer package, so macOS
asks for your password.

## Install on Windows

Requires Windows 10 or 11 (the .NET Framework 4.8 and the Edge WebView2 runtime they ship with).
No administrator rights needed.

**PowerShell (install or update):**

```powershell
irm https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest/download/install.ps1 | iex
```

**Or** download `ClaudeUtilisation.exe` from the [latest release](https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest)
and double-click it. The exe installs itself to `%LOCALAPPDATA%\Programs\ClaudeUtilisation`, appears in
*Settings › Apps › Installed apps*, starts with Windows and launches. Windows SmartScreen may warn
about an unrecognized app because the exe is not code-signed: choose *More info › Run anyway*.

On first launch a window opens to **sign in to claude.ai**. If Windows hides new tray icons, pin it
from *Settings › Personalization › Taskbar › Other system tray icons*.

### Update

- From the tray menu: click the notification, or **Install update X.Y.Z**, which appears when a new release is out (checked daily, or
  on demand with *Check for updates*).
- Or run the PowerShell command above again.

Either way the running copy is closed cleanly and replaced; settings and sign-in are kept.

### Update the Claude desktop app

ClaudeUtilisation also keeps the **Claude desktop app** up to date. Every 6 hours it compares the
installed version (MSIX, or the legacy per-user install) with the latest build Anthropic publishes
(`claude.ai/api/desktop/win32/<arch>/msix/latest/redirect`). The popup shows the installed version,
a notification announces a newer one, and the menu item **Update the Claude app: X › Y** downloads
it from `downloads.claude.ai` and installs it. Claude is closed during the update and reopened
afterwards. Because the MSIX registers a Windows service for Cowork, Windows may ask for
administrator approval. *Check for Claude app updates* checks on demand and installs right away
after a confirmation.

### Quit and uninstall

- **Quit** (tray menu) closes the app and removes it from startup. Launching it again from the Start
  menu restores startup.
- **Uninstall** from *Settings › Apps › Installed apps › ClaudeUtilisation*. This removes the app, its
  startup entry, its Start menu shortcut and its settings.

## Where the data comes from

ClaudeUtilisation reads the same usage data as the *Settings › Usage* page of claude.ai:

1. **claude.ai**, through a hidden WebView2 (Microsoft Edge) browser with its own profile, so the
   requests pass claude.ai's bot protection. Sign in once with *Sign in to claude.ai…*, or paste your
   `sessionKey` cookie with *Paste a session key…* (encrypted with Windows DPAPI, never leaves your PC).
2. **Claude Code**: if Claude Code is signed in on this PC, its credentials are used as a fallback.

These are the endpoints claude.ai and Claude Code use themselves; they are not a documented public
API and may change.

## Language

English or French, following the Windows display language by default. Change it from the tray
menu (*Language*).

## Files

| Path | Content |
|---|---|
| `%LOCALAPPDATA%\Programs\ClaudeUtilisation\` | The exe and its extracted WebView2 libraries |
| `%LOCALAPPDATA%\ClaudeUtilisation\config.json` | Settings (language, encrypted session key) |
| `%LOCALAPPDATA%\ClaudeUtilisation\WebView2Data\` | The sign-in browser profile |
| `%LOCALAPPDATA%\ClaudeUtilisation\error.log` | Error log |
| macOS: `~/Applications/ClaudeUtilisation.app` | The app |
| macOS: `~/Library/Application Support/ClaudeUtilisation/error.log` | Error log |
| macOS: `~/Library/LaunchAgents/io.github.binaryrulez.ClaudeUtilisation.plist` | Start at login |

## Build from source

The release exe is built by GitHub Actions; you do not need to build anything to use the app. To
work on it you need the .NET SDK 8 or later on Windows:

```powershell
dotnet build ClaudeUtilisation.sln -c Release
dotnet test tests/ClaudeUtilisation.Tests -c Release
```

| Folder | Content |
|---|---|
| `src/ClaudeUtilisation/Core` | Pure logic: JSON, usage model, icon layout, formatting, translations, settings |
| `src/ClaudeUtilisation/Data` | Data sources: claude.ai through WebView2, Claude Code credentials |
| `src/ClaudeUtilisation/UI` | Tray application, icon renderer, popup, dialogs |
| `src/ClaudeUtilisation/Setup` | Self-install, uninstall, autostart, updates, embedded libraries |
| `tests/` | Unit tests (xUnit) |
| `macos/Sources/ClaudeUtilisationCore` | macOS: pure logic (Swift), same rules as `Core` |
| `macos/Sources/ClaudeUtilisation` | macOS: menu bar app (AppKit + WebKit), updates, login item |
| `macos/Tests` | macOS unit tests (XCTest) |

The Mac app is a Swift package: `cd macos && swift test`, then `macos/build.sh 1.2.0 out` builds the
universal `.app` and its zip (Xcode command line tools, macOS 13+).

### Releasing

Bump `<Version>` in `Directory.Build.props`, add a section to `CHANGELOG.md` and push to `main`.
The workflow builds and tests both apps (Windows and macOS runners), runs their `--self-test`, and
publishes release `vX.Y.Z` with `ClaudeUtilisation.exe`, `install.ps1`, `ClaudeUtilisation-macOS.zip`,
`install-mac.sh` and checksums.

### Command line

| Option | Effect |
|---|---|
| *(none)* | Installs itself, unless it is already the installed copy (then runs in the tray) |
| `--install [--quiet]` | Installs or updates, then launches the app |
| `--uninstall [--quiet]` | Uninstalls (used by *Installed apps*) |
| `--self-test DIR` | Checks the embedded libraries and renders sample icons into DIR (used by CI) |

## License

[MIT](LICENSE) © 2026 BinaryRulez. Not affiliated with Anthropic.
