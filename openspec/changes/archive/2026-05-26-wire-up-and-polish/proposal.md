## Why

CodexBar 的核心 Provider 和 Cookie 解密代码已全部实现，但缺少连接层——用户无法在 Settings UI 中配置凭据（API Key、Cookie 导入、OAuth 设备流程），托盘图标显示硬编码百分比，Provider 启用状态不持久化。这些缺口导致应用虽然能编译运行，但实际无法为用户提供真实的用量数据。

## What Changes

- **Settings UI 添加凭据配置**：Providers tab 新增 API Key 输入框、Cookie 导入按钮（Chrome/Edge/Firefox）、OAuth 授权按钮（Copilot 设备流程）
- **Cursor Provider 接入 Cookie 注入**：在 Settings 中导入 Cursor cookies 后自动注入 CursorProvider
- **Copilot Provider 接入 OAuth 设备流程**：Settings 中添加 "Authorize GitHub" 按钮，触发设备流程并将 token 存入 CredentialStore
- **IconRenderer 接入真实用量数据**：从 UsageStore 提取实际 meter 百分比，替换硬编码的 65%/40%
- **Provider 启用状态持久化**：启动时从 CredentialStore 的 provider_state 表恢复已启用的 provider
- **移除 "Merge icons mode" 空实现**：删除无效 checkbox，避免用户困惑

## Capabilities

### New Capabilities
- `credential-config-ui`: Settings UI 中的凭据配置功能——API Key 输入、Cookie 导入、OAuth 设备流程触发
- `icon-data-binding`: 托盘图标从 UsageStore 获取真实用量数据并动态渲染

### Modified Capabilities
（无已有 spec 需要修改）

## Impact

- `CodexBar.App/UI/SettingsWindow.xaml(.cs)` — 大幅扩展 Providers tab
- `CodexBar.App/Tray/IconRenderer.cs` — 修改 Render 方法签名和调用方式
- `CodexBar.App/Tray/TrayIconController.cs` — 修改 UpdateIconFromStore 逻辑
- `CodexBar.App/App.xaml.cs` — 添加启动时 provider 状态恢复逻辑
- `CodexBar.Providers/Cursor/CursorProvider.cs` — 添加 Cookie 注入入口
- `CodexBar.Providers/Copilot/CopilotProvider.cs` — 添加 Token 注入入口
