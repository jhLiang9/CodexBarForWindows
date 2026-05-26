## ADDED Requirements

### Requirement: Cursor browser cookie fetch
The Cursor provider SHALL fetch usage data via browser cookies for cursor.com and cursor.sh domains. It SHALL read cookies from the user's selected browser and call the Cursor usage API.

#### Scenario: Cookie fetch succeeds
- **WHEN** Cursor cookies are available in the configured browser
- **THEN** the provider reads cookies and calls the Cursor usage API
- **AND** returns plan type, usage percentage, and billing reset time

#### Scenario: Cookies expired or missing
- **WHEN** Cursor cookies are not found or expired
- **THEN** the provider reports an error suggesting the user re-import cookies

### Requirement: Cursor plan and usage display
The Cursor provider SHALL display the user's plan name (free, pro, business), current usage against the plan limit, and the billing cycle reset date.

#### Scenario: Pro plan with usage
- **WHEN** the user has a Cursor Pro plan with 400/500 fast premium requests used
- **THEN** the usage UI shows "Pro" plan, 80% usage bar, and the next billing reset date

### Requirement: Cursor billing cycle countdown
The Cursor provider SHALL calculate and display a countdown to the next billing cycle reset based on the reset timestamp from the API.

#### Scenario: Billing reset countdown
- **WHEN** the billing reset is 3 days away
- **THEN** the usage UI displays "Resets in 3 days"
