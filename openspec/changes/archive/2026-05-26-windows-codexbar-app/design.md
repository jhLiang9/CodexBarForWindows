## Context

[CodexBar](https://github.com/steipete/CodexBar) is a macOS menu bar app (Swift/SwiftUI) that monitors AI coding tool usage limits. A community [Win-CodexBar](https://github.com/Finesssee/Win-CodexBar) port exists using Tauri + React + Rust, but this project builds a native Windows implementation using .NET 8 and WPF for deeper platform integration, simpler deployment (single binary), and familiarity with the C# ecosystem.

This is a greenfield project with no existing code. The target platform is Windows 10 (1809+) and Windows 11.

## Goals / Non-Goals

**Goals:**
- Native Windows system tray app with popup usage panel
- Support core providers: Claude, Codex, Gemini, Cursor, Copilot (expandable to more)
- Dynamic tray icon with session/weekly meter bars
- Settings UI for provider management, credentials, and refresh cadence
- Bundled CLI for scripting
- Browser cookie import (Chrome, Edge, Firefox) with DPAPI protection
- Local cost scan from JSONL logs (Claude, Codex)
- Auto-start with Windows (optional)
- Privacy-first: on-device only, opt-in cookie access

**Non-Goals:**
- macOS or Linux support
- Widget/gadget support (Windows has no native WidgetKit equivalent)
- Sparkle-style auto-update (use GitHub releases check instead)
- Supporting all 49 providers from Win-CodexBar — start with 5 core providers, architecture supports adding more
- Web dashboard WebView scraping (complex, brittle — defer to future)

## Decisions

### D1: .NET 8 WPF (not Tauri/Electron/WinUI 3)

**Choice:** WPF on .NET 8.
**Rationale:** Single-file publish produces one `.exe` with no runtime dependency. WPF is mature, well-documented, and supports system tray natively via `NotifyIcon`. No WebView2 dependency for core UI. WinUI 3 requires Windows App SDK with heavier deployment. Tauri/Electron add a browser runtime layer for what is fundamentally a simple UI.
**Alternatives:** Tauri (already done by Win-CodexBar), WinUI 3 (newer but heavier), Electron (bloated for this use case).

### D2: Project structure — layered architecture

```
src/
  CodexBar.sln
  CodexBar.App/           — WPF app (tray host, UI, app lifecycle)
  CodexBar.Core/          — Provider framework, fetch pipeline, models
  CodexBar.Providers/     — Provider implementations (Claude, Codex, etc.)
  CodexBar.Cookies/       — Browser cookie extraction library
  CodexBar.CLI/           — CLI entry point (codexbar usage/cost)
  CodexBar.Tests/         — Unit + integration tests
```

**Rationale:** Separating Core from Providers ensures adding a new provider doesn't touch shared code. The Cookie library is isolated because it handles sensitive browser data and DPAPI encryption. The CLI shares Core and Providers but has no WPF dependency.

### D3: Credential storage — DPAPI via Windows Credential Manager

**Choice:** Use Windows DPAPI (Data Protection API) to encrypt credentials stored in a local SQLite database. API keys and cookies are encrypted before storage and decrypted only in memory during fetch operations.
**Rationale:** DPAPI is the Windows standard for per-user encryption, tied to the Windows login. No master password needed. SQLite is lightweight, single-file, and suitable for local app state.
**Alternatives:** Windows Credential Manager directly (limited to 2560-byte blobs — too small for cookies), raw file with AES (requires key management), no encryption (unsafe).

### D4: Tray icon — WPF NotifyIcon with dynamic bitmap rendering

**Choice:** Use `Hardcodet.NotifyIcon.Wpf` (or `System.Windows.Forms.NotifyIcon` via interop) for the system tray. Render the icon as a `DrawingVisual` → `RenderTargetBitmap` to produce a dynamic 16x16 icon with two-bar meter.
**Rationale:** WPF has no built-in NotifyIcon — the Hardcodet library is the standard. Dynamic icon rendering via `DrawingVisual` gives pixel-level control for the meter bars without requiring icon files for each state.
**Alternatives:** Static icons per state (limited granularity), WinForms host for NotifyIcon (works but Hardcodet is cleaner).

### D5: Provider fetch — async pipeline with cancellation

**Choice:** Each provider implements `IProvider` with `Task<UsageResult> FetchAsync(CancellationToken ct)`. A `RefreshScheduler` runs all enabled providers concurrently with a configurable interval. Results aggregate into a thread-safe `UsageStore` that the UI observes.
**Rationale:** Async/await is natural for I/O-heavy provider fetches (HTTP, CLI processes, file reads). Concurrent fetches minimize total refresh time. `CancellationToken` supports app shutdown and manual refresh cancellation.
**Alternatives:** Sequential fetch (slower), Rx.NET (overkill for this scale), background timer (less control).

### D6: Settings persistence — JSON file in %AppData%

**Choice:** Store settings in `%LOCALAPPDATA%/CodexBar/settings.json`. Provider state (enabled/disabled, credentials) in `%LOCALAPPDATA%/CodexBar/state.db` (SQLite).
**Rationale:** JSON settings file is human-readable and version-control friendly. SQLite for state because credential encryption needs structured storage. `%LOCALAPPDATA%` is the standard location for per-user app data on Windows.
**Alternatives:** Registry (opaque, hard to debug), single JSON for everything (credentials in plaintext without extra effort).

### D7: Cookie extraction — direct SQLite read from browser profiles

**Choice:** Read cookies directly from browser SQLite databases at known paths (Chrome: `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Cookies`, Edge: similar path, Firefox: `%APPDATA%\Mozilla\Firefox\Profiles\*.default-release\cookies.sqlite`). Decrypt Chrome/Edge cookies using DPAPI with the browser's "Safe Storage" key. Firefox cookies use a separate NSS decryption.
**Rationale:** No external dependency needed. The approach mirrors the macOS Keychain-based cookie reading in the original CodexBar. DPAPI handles Chrome/Edge cookie decryption natively on Windows.
**Alternatives:** Selenium/browser automation (too heavy), WinHTTP cookie APIs (limited to own domain), libcurl (unnecessary).

### D8: CLI — shared library with separate entry point

**Choice:** `CodexBar.CLI` is a console app project referencing `CodexBar.Core` and `CodexBar.Providers`. Commands: `codexbar usage [-p <provider>]`, `codexbar cost [-p <provider>]`, `codexbar config <key> <value>`. Published as a single-file executable.
**Rationale:** Mirrors the macOS CodexBar's bundled CLI. Single-file publish makes it easy to add to PATH.

## Risks / Trade-offs

- **[Browser cookie format changes]** → Browsers may update cookie database schemas. Mitigation: defensive parsing with version checks; graceful degradation to manual cookie entry.
- **[Provider API instability]** → AI providers change their APIs frequently. Mitigation: each provider is isolated; failures don't cascade; clear error states in UI.
- **[WPF perception as legacy]** → WPF is mature but not the trendiest. Mitigation: .NET 8 keeps it modern; the UI is simple enough that framework choice matters less than reliability.
- **[Chrome cookie encryption complexity]** → Chrome v127+ may change cookie encryption (affects macOS too). Mitigation: the macOS CodexBar team tracks this; we follow their approach adapted for DPAPI.
- **[Single developer maintenance]** → Starting with 5 providers limits scope. Mitigation: provider abstraction makes adding providers straightforward; community PRs welcome.
- **[No auto-update]** → Users must download new releases manually. Mitigation: add a simple GitHub releases version check that shows a notification; future Sparkle-equivalent if needed.
