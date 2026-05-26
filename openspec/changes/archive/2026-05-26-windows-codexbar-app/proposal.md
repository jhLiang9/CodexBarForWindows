## Why

macOS users have CodexBar — a polished menu bar app that keeps AI coding tool usage limits visible at a glance. Windows developers using Claude Code, OpenAI Codex, Cursor, and other AI tools currently lack a native, lightweight system tray equivalent. This project delivers a Windows-native CodexBar: a system tray application that monitors session and weekly usage for multiple AI coding providers, so Windows developers never accidentally run out of tokens mid-session.

## What Changes

- Create a new Windows system tray application (WPF/.NET 8) that displays AI provider usage in a popup panel from the system tray
- Implement a provider abstraction layer supporting initial providers: Claude (OAuth + CLI fallback), Codex (CLI RPC), Gemini (OAuth), Cursor (browser cookies), Copilot (device flow)
- Show session (5-hour) and weekly usage meters with countdown timers for each enabled provider
- Render a dynamic tray icon with a two-bar meter (top = session, bottom = weekly) that dims on errors/stale data
- Provide a settings UI for enabling/disabling providers, configuring credentials (API keys, cookies, OAuth), and setting refresh cadence
- Include a bundled CLI (`codexbar.exe usage`, `codexbar.exe cost`) for scripting and CI
- Support Windows 10 (1809+) and Windows 11
- Read browser cookies from Chrome, Edge, and Firefox (opt-in, DPAPI-protected)
- Implement background refresh loop with configurable intervals (manual, 1m, 2m, 5m, 15m)

## Capabilities

### New Capabilities

- `system-tray-host`: System tray icon hosting, dynamic icon rendering, popup panel, and app lifecycle (no taskbar entry, startup-on-boot)
- `provider-framework`: Provider abstraction, registration, fetch pipeline, credential storage (DPAPI), and refresh scheduling
- `claude-provider`: Claude usage fetching via OAuth API, browser cookies, or CLI PTY fallback; session + weekly meters; local cost scan from JSONL logs
- `codex-provider`: Codex usage via CLI JSON-RPC and PTY fallback; session + weekly + credits; optional web dashboard enrichment; local cost scan
- `gemini-provider`: Gemini quota via Google OAuth (gcloud ADC); tier detection
- `cursor-provider`: Cursor usage via browser cookies; plan, usage, and billing resets
- `copilot-provider`: GitHub device flow OAuth + Copilot internal usage API
- `usage-ui`: Usage panel (provider cards with meters, countdowns, status), settings window (provider toggles, credential management, refresh cadence), and icon state machine
- `cli-interface`: Command-line interface for `codexbar usage`, `codexbar cost`, and `codexbar serve` (loopback API)
- `cookie-import`: Browser cookie extraction for Chrome, Edge, and Firefox with DPAPI decryption; opt-in only

### Modified Capabilities

_(None — this is a new project)_

## Impact

- **New codebase**: Full C#/.NET 8 WPF application with no existing code to modify
- **Dependencies**: .NET 8 SDK, WPF, System.Drawing (icon rendering), SQLite (local state), Newtonsoft.Json or System.Text.Json
- **Platform**: Windows 10 1809+ / Windows 11; requires WebView2 for settings UI (optional)
- **File system access**: Reads known paths — browser cookie databases, CLI config directories (`~/.claude/`, `~/.codex/`, etc.), JSONL log files
- **Security**: DPAPI for credential encryption; no passwords stored; cookies reused opt-in only
- **Distribution**: MSI installer or portable .exe via dotnet publish
