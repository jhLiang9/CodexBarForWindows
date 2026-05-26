## Why

安全审计发现多个漏洞，包括 CLI serve 命令无认证（本机任意进程/网页可读取所有 provider 用量数据）、Chromium 解密密钥未从内存清零、HttpClient 使用不当导致竞态和资源浪费。需按优先级分批修复。

## What Changes

- **CLI serve 安全加固**：添加随机 API key 认证、阻止浏览器跨域请求、隐藏内部错误细节
- **内存安全加固**：Chromium AES 密钥用后清零、Copilot token 不再用 public 属性暴露
- **网络与 RPC 加固**：Codex RPC 端口范围验证、CursorProvider 复用 HttpClient、CopilotProvider 修复 DefaultRequestHeaders 竞态和 UserAgent 累加
- **低优先级改进**：v20 cookie 解密失败日志提示

## Capabilities

### New Capabilities

- `serve-auth`: CLI serve 命令的认证和 CORS 安全机制

### Modified Capabilities

- `credential-config-ui`: CopilotProvider StoredToken 访问级别变更（public → private + 方法封装）

## Impact

- `CodexBar.CLI/Program.cs` — serve 命令添加认证和 CORS 逻辑
- `CodexBar.Cookies/ChromiumCookieImporterBase.cs` — 密钥内存清零 + v20 日志
- `CodexBar.Providers/Cursor/CursorProvider.cs` — HttpClient 复用
- `CodexBar.Providers/Copilot/CopilotProvider.cs` — token 封装 + headers 修复
- `CodexBar.Providers/Codex/CodexRpcClient.cs` — 端口范围验证
- `CodexBar.App/UI/SettingsWindow.xaml.cs` — 适配 CopilotProvider API 变更（如有）
