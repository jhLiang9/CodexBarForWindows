### Requirement: API Key 输入
当 Provider 的 AcceptedCredentials 包含 CredentialType.ApiKey 时，Settings UI 的 Provider 面板 SHALL 显示一个密码文本框和保存按钮。点击保存后 SHALL 将 API Key 经 DPAPI 加密后存入 CredentialStore。

#### Scenario: 输入并保存 API Key
- **WHEN** 用户在 Provider 面板的 API Key 文本框中输入 key 并点击保存
- **THEN** 系统将 key 加密存储到 CredentialStore，文本框清空，显示 "已保存" 状态

#### Scenario: 已有 API Key 时显示状态
- **WHEN** Provider 已有存储的 API Key
- **THEN** 面板显示 "已配置" 标签，文本框显示占位符文本

### Requirement: Cookie 导入
当 Provider 需要浏览器 cookies 时，Settings UI 的 Provider 面板 SHALL 显示浏览器选择下拉框（Chrome/Edge/Firefox）和 "导入" 按钮。点击导入后 SHALL 通过 CookieImportService 获取指定域名的 cookies 并存入 CredentialStore。

#### Scenario: 成功导入 cookies
- **WHEN** 用户选择浏览器并点击导入
- **THEN** 系统调用 CookieImportService 获取 cookies，存入 CredentialStore，显示成功状态

#### Scenario: 浏览器正在运行导致导入失败
- **WHEN** 浏览器锁定了 SQLite 文件导致导入失败
- **THEN** 系统显示错误提示 "请关闭浏览器后重试"

### Requirement: OAuth 设备流程触发
当 Provider 的 AcceptedCredentials 包含 CredentialType.OAuthToken 时，Settings UI 的 Provider 面板 SHALL 显示 "授权" 按钮。点击后 SHALL 启动 OAuth 设备流程，显示设备码，自动打开浏览器验证页面，后台轮询授权结果。

#### Scenario: 成功完成 OAuth 授权
- **WHEN** 用户点击 "授权" 并在浏览器中完成验证
- **THEN** 系统将 access_token 存入 CredentialStore，面板显示 "已授权" 状态

#### Scenario: OAuth 授权超时
- **WHEN** 用户在 15 分钟内未完成浏览器验证
- **THEN** 系统停止轮询，显示 "授权超时，请重试"

### Requirement: Copilot OAuth token 存储
CopilotProvider 的 OAuth token SHALL 通过 `SetOAuthToken(string)` 方法设置，不 SHALL 通过 public 属性暴露。StoredToken SHALL 为 private。

#### Scenario: 外部设置 Copilot OAuth token
- **WHEN** SettingsWindow 通过 `SetOAuthToken(token)` 设置 token
- **THEN** token 存储在 private field 中，FetchAsync 可正常使用

### Requirement: 配置变更后自动刷新
凭据配置成功后，系统 SHALL 自动触发 RefreshScheduler.RefreshOnceAsync 对该 Provider 执行一次数据拉取。

#### Scenario: 保存 API Key 后自动拉取
- **WHEN** 用户成功保存 API Key
- **THEN** 系统立即对该 Provider 执行一次 FetchAsync

### Requirement: Provider 启用状态持久化
App 启动时 SHALL 从 CredentialStore 的 provider_state 表恢复 Provider 启用状态。对于 enabled=true 的 Provider，SHALL 调用 RefreshScheduler.EnableProvider。

#### Scenario: 重启后恢复已启用的 Provider
- **WHEN** App 启动并初始化 RefreshScheduler
- **THEN** 系统从 CredentialStore 加载 provider_state，自动启用之前标记为 enabled 的 Provider

### Requirement: 移除 Merge Icons 模式
Settings UI 中 "Merge icons mode" checkbox SHALL 被移除，因为它没有实际实现。

#### Scenario: General tab 不包含 Merge Icons 选项
- **WHEN** 用户打开 Settings 的 General tab
- **THEN** 界面不显示 "Merge icons mode" 选项
