## 1. IconRenderer 真实数据绑定

- [x] 1.1 修改 TrayIconController.UpdateIconFromStore：遍历 UsageStore.GetAll()，提取所有 Provider 的 session/weekly meter 最大百分比
- [x] 1.2 修改 IconRenderer.Render 方法签名，接受 (float sessionPct, float weeklyPct, bool hasData) 参数
- [x] 1.3 无数据时 RenderWithUsage 显示灰色空条

## 2. Provider 启用状态持久化

- [x] 2.1 在 App.xaml.cs OnStartup 中，初始化 RefreshScheduler 后从 CredentialStore 加载 provider_state，对 enabled=true 的 Provider 调用 EnableProvider

## 3. Settings UI 凭据配置 - API Key

- [x] 3.1 在 SettingsWindow 的 BuildProviderPanel 中，当 AcceptedCredentials 包含 ApiKey 时添加密码文本框和保存按钮
- [x] 3.2 保存按钮点击事件：调用 CredentialStore.SaveCredential 加密存储 API Key，触发 RefreshOnceAsync
- [x] 3.3 面板加载时检查 CredentialStore 是否已有该 Provider 的 API Key，显示配置状态

## 4. Settings UI 凭据配置 - Cookie 导入

- [x] 4.1 在 Provider 面板中，当 Provider 需要 cookies 时添加浏览器选择下拉框（Chrome/Edge/Firefox）和导入按钮
- [x] 4.2 导入按钮点击事件：调用 CookieImportService.ImportCookies 获取 cookies，存入 CredentialStore，处理 SQLite 锁定异常
- [x] 4.3 确保导入成功后 Provider 的 FetchAsync 能从 CredentialStore 读取 cookies（Claude/Cursor Provider 接线）

## 5. Settings UI 凭据配置 - OAuth 设备流程

- [x] 5.1 在 Copilot Provider 面板中添加 "授权 GitHub" 按钮
- [x] 5.2 按钮点击事件：调用 CopilotDeviceFlow.StartAsync，弹窗显示设备码+验证 URL，Process.Start 打开浏览器
- [x] 5.3 后台轮询授权结果，成功后存入 CredentialStore 并更新 UI 状态，超时显示错误提示
- [x] 5.4 CopilotProvider.FetchAsync 从 CredentialStore 加载 stored token

## 6. 清理

- [x] 6.1 移除 SettingsWindow General tab 中的 "Merge icons mode" checkbox 及其空事件处理函数
