## ADDED Requirements

### Requirement: Copilot GitHub device flow
The Copilot provider SHALL authenticate via GitHub device flow OAuth. When the user enables Copilot, the app SHALL display a device code and prompt the user to authorize at github.com/login/device. The resulting token SHALL be stored encrypted with DPAPI.

#### Scenario: Device flow authorization
- **WHEN** the user enables the Copilot provider
- **THEN** the app displays a device code (e.g., "ABCD-1234") and a GitHub URL
- **AND** polls for authorization completion every 5 seconds
- **AND** stores the OAuth token encrypted on success

#### Scenario: Authorization timeout
- **WHEN** the user does not authorize within 15 minutes
- **THEN** the device flow expires and the provider reports a timeout error

### Requirement: Copilot usage API fetch
The Copilot provider SHALL fetch usage data via `api.github.com/copilot_internal/user` using the stored OAuth token.

#### Scenario: Usage fetch succeeds
- **WHEN** the OAuth token is valid and the API responds
- **THEN** the provider returns plan usage data including chat and code completion counts

#### Scenario: Token revoked
- **WHEN** the OAuth token has been revoked or expired
- **THEN** the provider reports an auth error and prompts re-authorization

### Requirement: Copilot gh CLI fallback
The Copilot provider SHALL support using the `gh` CLI token as a fallback when no OAuth token is stored, reading from `%USERPROFILE%\.config\gh\hosts.yml`.

#### Scenario: gh CLI token used
- **WHEN** no OAuth token is stored but gh CLI is authenticated
- **THEN** the provider reads the gh token and uses it for the Copilot API
