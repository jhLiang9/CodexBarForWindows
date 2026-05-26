## ADDED Requirements

### Requirement: System tray icon presence
The application SHALL create a system tray icon at startup and maintain it for the entire app lifetime. The app SHALL NOT appear in the Windows taskbar. Closing the main window SHALL hide it to the tray rather than exiting.

#### Scenario: App starts and shows tray icon
- **WHEN** the user launches CodexBar
- **THEN** a tray icon appears in the system notification area
- **AND** no taskbar button is shown

#### Scenario: Closing window hides to tray
- **WHEN** the user closes the popup panel or settings window
- **THEN** the window is hidden and the tray icon remains active
- **AND** the app continues running in the background

### Requirement: Tray icon context menu
The system tray icon SHALL provide a right-click context menu with options: Open Panel, Settings, Refresh Now, separator, and Exit.

#### Scenario: Right-click shows context menu
- **WHEN** the user right-clicks the tray icon
- **THEN** a context menu appears with: Open Panel, Settings, Refresh Now, and Exit

#### Scenario: Exit from context menu
- **WHEN** the user clicks Exit in the context menu
- **THEN** the application terminates completely and the tray icon is removed

### Requirement: Left-click opens usage panel
The system tray icon SHALL open a popup usage panel on left-click, positioned adjacent to the tray icon (above or beside the taskbar).

#### Scenario: Left-click opens popup
- **WHEN** the user left-clicks the tray icon
- **THEN** a usage panel popup appears near the tray area
- **AND** clicking outside the popup dismisses it

### Requirement: Dynamic tray icon meter
The tray icon SHALL render a dynamic 16x16 pixel icon with two horizontal bars: a thicker top bar representing session usage and a thinner bottom bar representing weekly usage. The icon SHALL dim when data is stale or providers have errors.

#### Scenario: Icon shows usage bars
- **WHEN** provider data is successfully fetched
- **THEN** the tray icon displays two bars where fill level corresponds to remaining usage percentage

#### Scenario: Icon dims on error
- **WHEN** a provider fetch fails or data is stale
- **THEN** the tray icon appears dimmed to indicate an issue

### Requirement: Auto-start with Windows
The application SHALL support an optional setting to launch automatically when the user logs in to Windows, implemented via a registry entry in `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`.

#### Scenario: Enable auto-start
- **WHEN** the user enables "Start with Windows" in settings
- **THEN** a registry entry is created in HKCU Run key pointing to the app executable
- **AND** the app launches on next user login

#### Scenario: Disable auto-start
- **WHEN** the user disables "Start with Windows" in settings
- **THEN** the registry entry is removed
- **AND** the app does not launch on next user login

### Requirement: Single instance enforcement
The application SHALL ensure only one instance runs at a time. If a second instance is launched, it SHALL activate the existing instance's panel and exit.

#### Scenario: Second launch activates existing instance
- **WHEN** the user launches CodexBar while it is already running
- **THEN** the existing instance's popup panel is shown
- **AND** the second instance exits immediately
