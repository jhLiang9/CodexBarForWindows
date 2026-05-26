## ADDED Requirements

### Requirement: Claude OAuth API fetch
The Claude provider SHALL fetch usage data via the Anthropic OAuth API when CLI credentials exist at `%USERPROFILE%\.claude\credentials`. It SHALL read the OAuth token, call the usage API, and parse session + weekly limits and usage.

#### Scenario: OAuth fetch succeeds
- **WHEN** Claude OAuth credentials exist and are valid
- **THEN** the provider fetches session usage (5-hour window) and weekly usage from the API
- **AND** returns both meter values with reset countdown timestamps

#### Scenario: OAuth token expired
- **WHEN** the OAuth token has expired
- **THEN** the provider attempts token refresh if a refresh token is available
- **AND** falls back to CLI PTY if refresh fails

### Requirement: Claude CLI PTY fallback
When OAuth and browser cookies are unavailable, the Claude provider SHALL fall back to running `claude` CLI and parsing usage output from a pseudo-terminal session.

#### Scenario: CLI fallback
- **WHEN** OAuth credentials and browser cookies are both unavailable
- **THEN** the provider launches `claude` CLI and parses usage output
- **AND** returns session and weekly meter values

### Requirement: Claude browser cookie fetch
The Claude provider SHALL support reading Anthropic session cookies from configured browsers (Chrome, Edge, Firefox) to fetch usage from the web API.

#### Scenario: Cookie-based fetch
- **WHEN** browser cookies for anthropic.com are available and cookie auth is enabled
- **THEN** the provider reads cookies and calls the Claude web usage API
- **AND** returns session and weekly meter values

### Requirement: Claude local cost scan
The Claude provider SHALL scan JSONL log files at `%USERPROFILE%\.claude\projects\**\*.jsonl` for the last 30 days to compute local cost usage.

#### Scenario: Cost scan with log files
- **WHEN** the user runs `codexbar cost -p claude`
- **THEN** the CLI scans Claude JSONL logs from the last 30 days
- **AND** returns total cost, token breakdown, and daily summary

#### Scenario: No log files found
- **WHEN** no Claude JSONL logs exist
- **THEN** the cost scan returns zero usage with a message indicating no logs found

### Requirement: Claude source priority
The Claude provider SHALL attempt auth sources in order: OAuth API → browser cookies → CLI PTY. The first successful source SHALL be used; failed sources SHALL be skipped.

#### Scenario: OAuth available and working
- **WHEN** OAuth credentials exist and the API responds successfully
- **THEN** only OAuth is used; cookie and CLI sources are not attempted

#### Scenario: Source fallback chain
- **WHEN** OAuth credentials are missing and cookies are configured but expired
- **THEN** the provider falls back through cookies to CLI PTY
