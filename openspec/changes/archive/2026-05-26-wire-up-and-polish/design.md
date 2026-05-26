## Context

CodexBar Windows 版已完成核心代码骨架——5个 Provider（Claude/Codex/Gemini/Cursor/Copilot）、Cookie 解密、CLI、系统托盘均实现了真实 API 调用。但连接层缺失：Settings UI 无法配置凭据，托盘图标显示硬编码数据，Provider 启用状态不持久化。

当前 SettingsWindow 的 Providers tab 仅有 checkbox 开关，没有凭据输入入口。IconRenderer.UpdateIconFromStore 总是传递固定百分比。

## Goals / Non-Goals

**Goals:**
- 用户能在 Settings UI 中配置各 Provider 的凭据（API Key、Cookie 导入、OAuth）
- 托盘图标显示真实用量数据
- Provider 启用状态在重启后恢复
- Cursor/Copilot Provider 能接收外部注入的凭据

**Non-Goals:**
- 新增 Provider
- Cookie v20 app-bound 加密支持（Chrome 127+，需要单独处理）
- 自动检测已安装的浏览器/CLI 工具
- 打包安装程序（MSIX/MSI）

## Decisions

### D1: Settings UI 凭据配置采用统一面板模式

每个 Provider 在 Providers tab 展开为一个面板，包含：
- 开关 checkbox（已有）
- 凭据类型标签（已有，显示 AcceptedCredentials）
- 根据凭据类型动态显示：API Key 文本框、Cookie 导入下拉框+按钮、OAuth 授权按钮

**替代方案**：为每个 Provider 创建独立弹窗——太重，且 Provider 数量有限（5个），直接内联面板更简洁。

### D2: Cookie 导入通过 CookieImportService 直接注入

SettingsWindow 调用 `CookieImportService.ImportCookies(domain)` 获取 cookies，将结果存入 CredentialStore。Provider 在 FetchAsync 时从 CredentialStore 读取。

不直接将 cookie 字符串传递给 Provider 实例——用 CredentialStore 作为中间存储层，保持 Provider 无状态。

### D3: Copilot OAuth 设备流程在 Settings UI 内触发

点击 "Authorize GitHub" 按钮后：
1. 调用 `CopilotDeviceFlow.StartAsync()` 获取设备码和验证 URL
2. 弹窗显示设备码，自动打开浏览器到验证页面
3. 后台轮询直到用户授权或超时
4. 成功后将 access_token 存入 CredentialStore

### D4: IconRenderer 从 UsageStore 提取最大使用百分比

遍历所有 provider 的 UsageResult，找到 session meter 的最大百分比作为图标主条，weekly meter 作为副条。无数据时显示灰色空条。

### D5: 启动时恢复 Provider 启用状态

App.xaml.cs 在初始化 RefreshScheduler 后，从 CredentialStore 加载 provider_state 表，对每个 enabled=true 的 provider 调用 EnableProvider。

## Risks / Trade-offs

- [Cookie 导入需要浏览器关闭] → 提示用户关闭浏览器后重试，SQLite 文件锁会导致 ImportCookies 失败
- [OAuth 设备流程可能超时] → 显示倒计时，超时后提示重试
- [Provider 凭据变更需要刷新] → 配置完成后自动触发 RefreshOnceAsync
