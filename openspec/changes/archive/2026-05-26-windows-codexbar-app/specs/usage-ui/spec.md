## ADDED Requirements

### Requirement: Usage panel popup
The system SHALL display a popup panel when the tray icon is clicked. The panel SHALL show a card for each enabled provider with provider name, icon, usage meters (session and weekly), reset countdowns, and error/status indicators.

#### Scenario: Multiple providers displayed
- **WHEN** the user has Claude, Codex, and Cursor enabled
- **THEN** the popup shows three provider cards, each with their respective meters and countdowns

#### Scenario: Provider error shown
- **WHEN** a provider fetch has failed
- **THEN** the provider card displays an error icon and brief error message
- **AND** the card is visually dimmed compared to healthy providers

### Requirement: Usage meter bars
Each provider card SHALL display progress bars for session usage (5-hour window) and weekly usage. Bars SHALL fill based on usage percentage (green → yellow → red as usage increases). The reset countdown SHALL be shown below each bar.

#### Scenario: Session meter at 60%
- **WHEN** a provider has used 60% of its session limit
- **THEN** the session bar shows 60% fill in yellow
- **AND** displays the time remaining until session reset

#### Scenario: Weekly meter exhausted
- **WHEN** weekly usage has reached 100%
- **THEN** the weekly bar shows full fill in red
- **AND** displays the time until weekly reset

### Requirement: Settings window
The system SHALL provide a settings window accessible from the tray context menu. Settings SHALL include: Providers tab (enable/disable per provider, credential configuration), General tab (refresh cadence, auto-start, merge icons mode), and About tab (version, links).

#### Scenario: Enable provider
- **WHEN** the user enables a provider in settings
- **THEN** the provider appears in the usage panel on next refresh
- **AND** a credential configuration section appears for that provider

#### Scenario: Change refresh cadence
- **WHEN** the user changes the refresh interval from 5m to 2m
- **THEN** the refresh scheduler updates to the new interval immediately
- **AND** the next refresh occurs within the new interval

### Requirement: Provider credential configuration
The settings window SHALL allow users to configure credentials per provider: API keys (text input), browser cookie import (browser picker + import button), and OAuth device flow (authorization button).

#### Scenario: Enter API key
- **WHEN** the user types an API key for a provider that uses API key auth
- **THEN** the key is stored encrypted with DPAPI
- **AND** a masked representation (last 4 chars) is shown in the UI

#### Scenario: Import browser cookies
- **WHEN** the user clicks "Import Cookies" and selects Chrome
- **THEN** the app reads cookies from Chrome for the provider's domain
- **AND** stores them encrypted
- **AND** shows a success message with cookie count

### Requirement: Merge icons mode
The system SHALL support a "Merge Icons" option that combines all enabled providers into a single tray icon with a provider switcher and optional overview tab showing up to three providers simultaneously.

#### Scenario: Enable merge mode
- **WHEN** the user enables Merge Icons in settings
- **THEN** all provider tray icons collapse into one icon
- **AND** the popup shows a provider switcher dropdown

#### Scenario: Disable merge mode
- **WHEN** the user disables Merge Icons
- **THEN** each enabled provider gets its own tray icon (if multi-icon mode is supported) or the primary provider is shown
