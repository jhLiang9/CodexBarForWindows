## ADDED Requirements

### Requirement: CLI usage command
The CLI SHALL support `codexbar usage [-p <provider>]` to display current usage for a specific provider or all enabled providers. Output SHALL be formatted as a human-readable table with columns: Provider, Session %, Session Reset, Weekly %, Weekly Reset, Status.

#### Scenario: Usage for single provider
- **WHEN** the user runs `codexbar usage -p claude`
- **THEN** the CLI outputs Claude's current session and weekly usage in a table row
- **AND** exits with code 0 on success

#### Scenario: Usage for all providers
- **WHEN** the user runs `codexbar usage -p all`
- **THEN** the CLI outputs a table row for each enabled provider
- **AND** exits with code 0

#### Scenario: Provider not found
- **WHEN** the user runs `codexbar usage -p nonexistent`
- **THEN** the CLI outputs an error message and exits with code 1

### Requirement: CLI cost command
The CLI SHALL support `codexbar cost [-p <provider>]` to scan local JSONL logs and compute cost usage for the last 30 days. Output SHALL include total cost, token breakdown, and daily summary.

#### Scenario: Cost for Claude
- **WHEN** the user runs `codexbar cost -p claude`
- **THEN** the CLI scans Claude JSONL logs and outputs total cost with a daily breakdown
- **AND** exits with code 0

#### Scenario: No logs found
- **WHEN** no JSONL logs exist for the specified provider
- **THEN** the CLI outputs "No usage data found" and exits with code 0

### Requirement: CLI config command
The CLI SHALL support `codexbar config <key> [value]` to read and write configuration values. Running without a value SHALL display the current value.

#### Scenario: Read config value
- **WHEN** the user runs `codexbar config refresh-cadence`
- **THEN** the CLI outputs the current refresh cadence value (e.g., "5m")

#### Scenario: Set config value
- **WHEN** the user runs `codexbar config refresh-cadence 2m`
- **THEN** the CLI updates the setting and outputs "refresh-cadence set to 2m"

### Requirement: CLI JSON output
The CLI SHALL support a `--json` flag on all commands to output results as structured JSON for programmatic consumption.

#### Scenario: JSON usage output
- **WHEN** the user runs `codexbar usage --json`
- **THEN** the CLI outputs a JSON array of provider usage objects
- **AND** each object contains provider, session, weekly, and status fields

### Requirement: CLI serve command
The CLI SHALL support `codexbar serve` to start a local HTTP server (default port 37271) that provides usage data via a REST API for scripting and integrations.

#### Scenario: Serve mode starts
- **WHEN** the user runs `codexbar serve`
- **THEN** a local HTTP server starts on port 37271
- **AND** GET /usage returns current usage data as JSON
