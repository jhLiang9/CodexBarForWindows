## ADDED Requirements

### Requirement: Gemini OAuth quota fetch
The Gemini provider SHALL fetch usage quota via Google OAuth using Application Default Credentials (ADC) obtained from `gcloud auth application-default login`. It SHALL call the `retrieveUserQuota` API to get quota limits and usage.

#### Scenario: ADC credentials available
- **WHEN** gcloud ADC credentials exist and are valid
- **THEN** the provider calls the Gemini quota API
- **AND** returns quota usage as a percentage meter

#### Scenario: ADC credentials expired
- **WHEN** the ADC access token has expired
- **THEN** the provider attempts token refresh using the stored refresh token
- **AND** if refresh succeeds, proceeds with the quota fetch
- **AND** if refresh fails, reports an auth error

### Requirement: Gemini tier detection
The Gemini provider SHALL detect the user's subscription tier (free, pay-as-you-go, etc.) via the `loadCodeAssist` API and display it alongside usage data.

#### Scenario: Tier detection succeeds
- **WHEN** the quota fetch succeeds
- **THEN** the provider also fetches the user's plan tier
- **AND** displays the tier name in the usage UI

### Requirement: Gemini no ADC fallback
When ADC credentials are not available, the Gemini provider SHALL report an error with a clear message instructing the user to run `gcloud auth application-default login`.

#### Scenario: No credentials configured
- **WHEN** no gcloud ADC credentials exist
- **THEN** the provider reports an error: "Run `gcloud auth application-default login` to set up Gemini"
