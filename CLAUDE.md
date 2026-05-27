# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

CodexBar for Windows — a WPF system tray app that monitors AI coding tool usage (Claude, Codex, Copilot, Cursor, Gemini). Shows session/weekly usage meters as a dynamic tray icon with a hover popup for details.

## Build & Test Commands

```bash
dotnet build src/CodexBar.sln                          # Build solution
dotnet build src/CodexBar.sln -c Release               # Release build
dotnet test src/CodexBar.sln                            # Run all tests
dotnet test src/CodexBar.sln --filter "FullyQualifiedName~DpapiTests"  # Run single test class
dotnet publish src/CodexBar.App/CodexBar.App.csproj -c Release  # Publish GUI (outputs CodexBar.exe)
dotnet publish src/CodexBar.CLI/CodexBar.CLI.csproj -c Release  # Publish CLI (outputs codexbar.exe)
```

Requires .NET 8 SDK on Windows. All projects target `net8.0-windows`.

## Architecture

**Solution**: `src/CodexBar.sln` with 6 projects under `src/`.

```
CodBar.Core (models, IProvider interface, credential/usage storage, refresh scheduler)
├── CodBar.Cookies (browser cookie extraction: Chrome, Edge, Firefox)
│   └── ChromiumCookieImporterBase → ChromeCookieImporter, EdgeCookieImporter, FirefoxCookieImporter
└── CodBar.Providers (provider implementations)
    ├── Claude/  — OAuth → cookie → CLI fallback chain; cost scanner reads ~/.claude JSONL logs
    ├── Codex/   — JSON-RPC over TCP → CLI fallback; cost scanner reads ~/.codex sessions
    ├── Copilot/ — GitHub device flow OAuth or gh CLI token fallback
    ├── Cursor/  — cookie-based API usage
    └── Gemini/  — Google Cloud ADC OAuth, quota API

CodBar.App (WPF system tray — entry point, single-instance mutex)
├── Tray/TrayIconController  — context menu, dynamic icon
├── Tray/IconRenderer        — renders 16x16 two-bar meter (session + weekly) with color coding
├── UI/UsagePopup            — borderless hover popup with provider cards
└── UI/SettingsWindow        — tabbed settings (provider creds, general, about)

CodBar.CLI (console app — verbs: usage, cost, config, serve)
  └── serve command: requires Bearer token auth, blocks browser cross-origin requests
CodBar.Tests (xunit — UsageStore, ProviderRegistry, DpapiHelper tests)
```

**Provider pattern**: Implement `IProvider` (from `CodexBar.Core/Providers/IProvider.cs`) and the assembly-scanning `ProviderRegistry` auto-discovers it. Each provider declares its accepted `CredentialType`s and implements `FetchAsync()` returning `UsageResult` with `MeterValue` list.

**Credential storage**: `CredentialStore` uses SQLite (`%LOCALAPPDATA%\CodexBar\credentials.db`) with DPAPI-encrypted values via `DpapiHelper`.

**Refresh loop**: `RefreshScheduler` runs concurrent provider fetches on a configurable interval, raising events that `UsageStore` and `TrayIconController` subscribe to.

## Principles

### Think Before Coding

Don't assume. Don't hide confusion. Surface tradeoffs.

- State assumptions explicitly — if uncertain, ask rather than guess
- Present multiple interpretations — don't pick silently when ambiguity exists
- Push back when warranted — if a simpler approach exists, say so
- Stop when confused — name what's unclear and ask for clarification

### Goal-Driven Execution

Define success criteria. Loop until verified.

Transform imperative tasks into verifiable goals:

- "Add validation" → "Write tests for invalid inputs, then make them pass"
- "Fix the bug" → "Write a test that reproduces it, then make it pass"
- "Refactor X" → "Ensure tests pass before and after"

For multi-step tasks, state a brief plan with verification at each step. Strong success criteria enable independent execution. Weak criteria ("make it work") require constant clarification.

## Conventions

- C# style: see `src/.editorconfig` — 4-space indent, expression-bodied members preferred, `var` for apparent types
- XAML: 2-space indent
- Both App and CLI are published as self-contained single-file (`PublishSingleFile=true`, `SelfContained=true`, `RuntimeIdentifier=win-x64`)
- No cross-platform support — Windows-only APIs (DPAPI, WPF, registry for auto-start)
- Provider tokens must be set via methods (e.g. `SetOAuthToken`), never exposed as public properties
- Use `HttpRequestMessage` for per-request headers, never mutate static `HttpClient.DefaultRequestHeaders`
- Sensitive byte arrays (encryption keys) must be zeroed with `CryptographicOperations.ZeroMemory` after use

## CI/CD

- **CI** (`.github/workflows/ci.yml`): format check, build, and test on push to main and PRs, `windows-latest` runner
- **Release** (`.github/workflows/release.yml`): triggered by `v*.*.*` tags, publishes both exe and creates GitHub Release
- **Dependabot** (`.github/dependabot.yml`): weekly checks for NuGet and GitHub Actions updates
