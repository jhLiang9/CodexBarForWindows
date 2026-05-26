## ADDED Requirements

### Requirement: Chrome cookie extraction
The system SHALL be able to read cookies from Google Chrome's cookie database at `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Cookies` (and Default profile subfolders). Chrome cookies SHALL be decrypted using DPAPI with the "Chrome Safe Storage" key.

#### Scenario: Read Chrome cookies
- **WHEN** the user imports cookies for a provider from Chrome
- **THEN** the system reads the Chrome cookie database
- **AND** decrypts cookies using DPAPI and Chrome Safe Storage key
- **AND** returns cookies matching the provider's domain

#### Scenario: Chrome not installed
- **WHEN** Chrome's cookie database does not exist
- **THEN** the import returns an error indicating Chrome is not installed

#### Scenario: Chrome is running (database locked)
- **WHEN** Chrome is running and the database is locked
- **THEN** the system copies the database to a temp file and reads from the copy

### Requirement: Edge cookie extraction
The system SHALL be able to read cookies from Microsoft Edge's cookie database at `%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Cookies`. Edge cookies SHALL be decrypted using DPAPI with the "Microsoft Edge Safe Storage" key.

#### Scenario: Read Edge cookies
- **WHEN** the user imports cookies for a provider from Edge
- **THEN** the system reads and decrypts Edge cookies for the specified domain

### Requirement: Firefox cookie extraction
The system SHALL be able to read cookies from Firefox's cookie database at `%APPDATA%\Mozilla\Firefox\Profiles\*.default-release\cookies.sqlite`. Firefox cookies SHALL be decrypted using the NSS key derived from `key4.db` and `logins.json`.

#### Scenario: Read Firefox cookies
- **WHEN** the user imports cookies for a provider from Firefox
- **THEN** the system reads and decrypts Firefox cookies for the specified domain

### Requirement: Cookie opt-in consent
Cookie import SHALL only proceed after explicit user consent. The system SHALL NOT read browser cookies automatically. Each import action SHALL be user-initiated from the provider's credential configuration in settings.

#### Scenario: First cookie import
- **WHEN** the user clicks "Import Cookies" for the first time
- **THEN** a consent dialog explains what data will be read and from which browser
- **AND** cookies are only imported after the user confirms

### Requirement: Cookie storage and refresh
Imported cookies SHALL be stored encrypted with DPAPI in the local database. The system SHALL track cookie expiry and prompt for re-import when cookies expire.

#### Scenario: Cookies stored encrypted
- **WHEN** cookies are successfully imported
- **THEN** they are encrypted with DPAPI before storage
- **AND** only decrypted in memory during provider fetches

#### Scenario: Expired cookie detection
- **WHEN** stored cookies have passed their expiry date
- **THEN** the provider reports a credential error suggesting cookie re-import
