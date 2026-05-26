## MODIFIED Requirements

### Requirement: Copilot OAuth token 存储
CopilotProvider 的 OAuth token SHALL 通过 `SetOAuthToken(string)` 方法设置，不 SHALL 通过 public 属性暴露。StoredToken SHALL 为 private。

#### Scenario: 外部设置 Copilot OAuth token
- **WHEN** SettingsWindow 通过 `SetOAuthToken(token)` 设置 token
- **THEN** token 存储在 private field 中，FetchAsync 可正常使用
