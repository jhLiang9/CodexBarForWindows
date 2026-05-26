## ADDED Requirements

### Requirement: Provider interface
The system SHALL define an `IProvider` interface that all providers implement, with methods for fetching usage data, reporting provider metadata (name, ID, icon), and supporting capability queries (session, weekly, credits).

#### Scenario: Provider registration
- **WHEN** the application starts
- **THEN** all compiled-in providers are discovered and registered in a provider registry
- **AND** each provider exposes its ID, display name, and supported meter types

### Requirement: Refresh scheduler
The system SHALL include a refresh scheduler that runs all enabled providers on a configurable interval (manual, 1m, 2m, 5m, 15m). Fetches for different providers SHALL run concurrently.

#### Scenario: Periodic refresh
- **WHEN** refresh cadence is set to a non-manual interval
- **THEN** all enabled providers are fetched concurrently at the specified interval
- **AND** the UI is updated with fresh results after each cycle

#### Scenario: Manual refresh
- **WHEN** refresh cadence is set to manual
- **THEN** providers are only fetched when the user clicks "Refresh Now"

### Requirement: Usage store
The system SHALL maintain a thread-safe usage store that aggregates the latest fetch result for each provider. The UI SHALL observe changes to the store for real-time updates.

#### Scenario: Store updated after fetch
- **WHEN** a provider fetch completes successfully
- **THEN** the usage store is updated with the new result
- **AND** any subscribed UI elements receive a change notification

### Requirement: Credential storage with DPAPI
The system SHALL store provider credentials (API keys, cookies, tokens) in a local SQLite database encrypted with Windows DPAPI. Credentials SHALL be decrypted only in memory during fetch operations and never written to log files.

#### Scenario: Save and retrieve API key
- **WHEN** a user enters an API key for a provider
- **THEN** the key is encrypted with DPAPI and stored in the local database
- **AND** the key can be decrypted and used for subsequent fetches

#### Scenario: Credential isolation
- **WHEN** credentials are stored for one provider
- **THEN** they are NOT accessible to other providers or external applications

### Requirement: Error handling and stale data
The system SHALL track the timestamp of each successful fetch. If a provider's data is older than 2x the refresh interval, it SHALL be marked as stale. Failed fetches SHALL be retried on the next cycle with no exponential backoff.

#### Scenario: Stale data detection
- **WHEN** a provider's last successful fetch was more than 2x the refresh interval ago
- **THEN** the provider's data is flagged as stale in the usage store
- **AND** the tray icon dims for that provider

#### Scenario: Fetch failure handling
- **WHEN** a provider fetch fails
- **THEN** an error status is recorded with the failure reason
- **AND** the previous successful data (if any) remains displayed with a stale indicator
- **AND** the fetch is retried on the next scheduled cycle
