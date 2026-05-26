## 1. Project Scaffolding

- [x] 1.1 Create .NET 8 solution with projects: CodexBar.App (WPF), CodexBar.Core (library), CodexBar.Providers (library), CodexBar.Cookies (library), CodexBar.CLI (console), CodexBar.Tests (xUnit)
- [x] 1.2 Configure solution-level Directory.Build.props with common settings (nullable, implicit usings, lang version)
- [x] 1.3 Add NuGet references: Hardcodet.NotifyIcon.Wpf, Microsoft.Data.Sqlite, System.Text.Json, CommandLineParser (for CLI)
- [x] 1.4 Add .editorconfig and global using patterns

## 2. Core — Provider Framework

- [x] 2.1 Define `IProvider` interface with ProviderId, DisplayName, SupportedMeters, FetchAsync(CancellationToken), and capability queries
- [x] 2.2 Create `ProviderRegistry` that discovers and registers all IProvider implementations via reflection
- [x] 2.3 Define models: UsageResult, MeterValue, MeterType (Session, Weekly, Credits), ProviderStatus, CredentialType
- [x] 2.4 Implement `UsageStore` — thread-safe observable store that holds the latest UsageResult per provider and raises change notifications
- [x] 2.5 Implement `RefreshScheduler` — configurable interval timer that runs all enabled providers concurrently via Task.WhenAll with cancellation support
- [x] 2.6 Implement DPAPI credential storage — encrypt/decrypt helpers using System.Security.Cryptography.DPAPI, stored in SQLite table
- [x] 2.7 Create SQLite schema initialization (credentials table, provider state table) using Microsoft.Data.Sqlite

## 3. Core — Cookie Import Library

- [x] 3.1 Implement Chrome cookie reader — copy locked database to temp file, query cookies table, decrypt using DPAPI + Chrome Safe Storage key
- [x] 3.2 Implement Edge cookie reader — same approach as Chrome with Edge-specific paths and Safe Storage key
- [x] 3.3 Implement Firefox cookie reader — read from cookies.sqlite, decrypt using NSS key4.db/logins.json derivation
- [x] 3.4 Create `ICookieImporter` interface and `CookieImportService` that routes to the correct browser implementation
- [x] 3.5 Add opt-in consent flow — only import after explicit user action

## 4. Provider — Claude

- [x] 4.1 Implement Claude OAuth token reader — parse `%USERPROFILE%\.claude\credentials` for access/refresh tokens
- [x] 4.2 Implement Claude OAuth API client — call Anthropic usage API with token, parse session + weekly limits
- [x] 4.3 Implement Claude token refresh logic using stored refresh token
- [x] 4.4 Implement Claude CLI PTY fallback — launch `claude` process, capture and parse usage output
- [x] 4.5 Implement Claude browser cookie auth — read anthropic.com cookies, call web usage API
- [x] 4.6 Implement source priority chain: OAuth → cookies → CLI PTY
- [x] 4.7 Implement Claude local cost scan — scan `%USERPROFILE%\.claude\projects\**\*.jsonl`, parse cost/token entries, compute 30-day totals

## 5. Provider — Codex

- [x] 5.1 Implement Codex CLI JSON-RPC client — connect to local Codex app-server, call account/read and rateLimits/read
- [x] 5.2 Implement Codex PTY fallback — launch codex CLI, parse /status output
- [x] 5.3 Implement Codex local cost scan — scan `%USERPROFILE%\.codex\sessions\**\*.jsonl`, parse entries
- [x] 5.4 Implement Codex meter computation — session percentage, weekly percentage, credits remaining

## 6. Provider — Gemini

- [x] 6.1 Implement gcloud ADC credential reader — parse `%APPDATA%\gcloud\application_default_credentials.json`
- [x] 6.2 Implement Google OAuth token refresh using stored refresh token
- [x] 6.3 Implement Gemini quota API client — call retrieveUserQuota, parse quota limits and usage
- [x] 6.4 Implement tier detection via loadCodeAssist API

## 7. Provider — Cursor

- [x] 7.1 Implement Cursor browser cookie fetch — read cursor.com/cursor.sh cookies, call Cursor usage API
- [x] 7.2 Parse Cursor response — plan type, usage counts, billing reset timestamp
- [x] 7.3 Implement billing cycle countdown calculation from reset timestamp

## 8. Provider — Copilot

- [x] 8.1 Implement GitHub device flow OAuth — display device code, poll for authorization, store token
- [x] 8.2 Implement Copilot usage API client — call api.github.com/copilot_internal/user with OAuth token
- [x] 8.3 Implement gh CLI token fallback — read from `%USERPROFILE%\.config\gh\hosts.yml`

## 9. System Tray Host

- [x] 9.1 Create App.xaml with no-window startup — override OnStartup to initialize tray icon without showing a window
- [x] 9.2 Integrate Hardcodet.NotifyIcon.Wpf — configure tray icon with context menu (Open Panel, Settings, Refresh Now, Exit)
- [x] 9.3 Implement dynamic icon rendering — DrawingVisual with two-bar meter, render to RenderTargetBitmap, assign to NotifyIcon.Icon
- [x] 9.4 Implement icon state machine — normal, dimmed (error/stale), error overlay
- [x] 9.5 Implement single-instance enforcement — named Mutex with fallback activation
- [x] 9.6 Implement auto-start registry management (HKCU\...\Run)
- [x] 9.7 Implement popup panel positioning — show WPF popup near tray icon on left-click, dismiss on click-outside

## 10. Usage UI

- [x] 10.1 Create provider card UserControl — provider name, icon, session meter bar, weekly meter bar, countdown labels, error indicator
- [x] 10.2 Create popup panel layout — scrollable StackPanel of provider cards, header with last-refresh timestamp and refresh button
- [x] 10.3 Implement meter bar color logic — green (< 50%), yellow (50-80%), red (> 80%)
- [x] 10.4 Create settings window with tab control: Providers, General, About
- [x] 10.5 Implement Providers tab — list of providers with enable/disable toggles, credential configuration sections per provider
- [x] 10.6 Implement General tab — refresh cadence dropdown, auto-start toggle, merge icons toggle
- [x] 10.7 Implement About tab — version, GitHub link, license info
- [x] 10.8 Implement merge icons mode — single icon with provider switcher dropdown in popup

## 11. CLI Interface

- [x] 11.1 Set up CommandLineParser with verbs: UsageCommand, CostCommand, ConfigCommand, ServeCommand
- [x] 11.2 Implement `codexbar usage` — instantiate UsageStore, run fetch, format table output
- [x] 11.3 Implement `codexbar cost` — run JSONL scan for specified provider, output cost summary
- [x] 11.4 Implement `codexbar config` — read/write settings.json values
- [x] 11.5 Add `--json` flag support to all commands for structured output
- [x] 11.6 Implement `codexbar serve` — lightweight HTTP listener on port 37271 serving usage JSON

## 12. Integration & Polish

- [x] 12.1 Wire provider registry → refresh scheduler → usage store → UI observation pipeline end-to-end
- [x] 12.2 Implement app lifecycle: startup → load settings → init providers → start refresh → show tray
- [x] 12.3 Add error logging to file (%LOCALAPPDATA%\CodexBar\logs\) with rotation
- [x] 12.4 Add version check against GitHub releases API — show notification on new version available
- [x] 12.5 Configure single-file publish profile for both App and CLI projects
- [x] 12.6 Write unit tests for provider framework (UsageStore, RefreshScheduler, credential encryption)
- [x] 12.7 Write integration tests for cookie import (mock browser databases)
- [x] 12.8 Create app icon assets (ico file for tray, exe icon)
