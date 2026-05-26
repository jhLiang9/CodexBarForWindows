## ADDED Requirements

### Requirement: Codex CLI JSON-RPC fetch
The Codex provider SHALL fetch usage data via the Codex CLI JSON-RPC interface by connecting to the local Codex app server at `codex ... app-server` and calling `account/read` and `account/rateLimits/read`.

#### Scenario: RPC fetch succeeds
- **WHEN** the Codex CLI is installed and authenticated
- **THEN** the provider connects to the local RPC server
- **AND** fetches account info and rate limits
- **AND** returns session usage, weekly usage, and credits

#### Scenario: Codex CLI not installed
- **WHEN** the Codex CLI is not found on PATH
- **THEN** the provider reports an error indicating Codex CLI is not available

### Requirement: Codex CLI PTY fallback
When the RPC interface is unavailable, the Codex provider SHALL fall back to running `codex` CLI in PTY mode and parsing `/status` output.

#### Scenario: PTY fallback
- **WHEN** the RPC connection fails or times out
- **THEN** the provider launches `codex` CLI and parses status output
- **AND** returns available usage metrics

### Requirement: Codex local cost scan
The Codex provider SHALL scan JSONL log files at `%USERPROFILE%\.codex\sessions\**\*.jsonl` for the last 30 days to compute local cost usage.

#### Scenario: Cost scan with log files
- **WHEN** the user runs `codexbar cost -p codex`
- **THEN** the CLI scans Codex JSONL logs from the last 30 days
- **AND** returns total cost with model breakdown

### Requirement: Codex session and weekly meters
The Codex provider SHALL report session usage (current rate limit window), weekly usage (if available), and remaining credits (if available) as separate meter values.

#### Scenario: All meter types available
- **WHEN** Codex returns session limits, weekly limits, and credit balance
- **THEN** the provider reports three distinct meter values: session percentage, weekly percentage, and remaining credits

#### Scenario: Only session available
- **WHEN** Codex returns only session rate limits
- **THEN** the provider reports session percentage only
- **AND** weekly and credits meters show as unavailable
