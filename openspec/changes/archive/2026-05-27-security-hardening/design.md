## Context

CodexBar CLI 的 `serve` 命令通过 HttpListener 在 localhost 上暴露 JSON API，当前无任何认证。多个 provider 在处理敏感数据（cookie 解密密钥、OAuth token）时存在内存泄露和并发安全问题。

## Goals / Non-Goals

**Goals:**
- serve 命令只允许持有 API key 的调用方访问
- 阻止浏览器跨域请求访问本地 API
- 敏感加密材料用后从内存清零
- 修复 HttpClient 使用不当导致的竞态和资源浪费

**Non-Goals:**
- Claude CLI / gh CLI / gcloud ADC 的外部存储格式不在修复范围
- .NET 字符串不可变导致的内存驻留无法解决
- 日志文件 ACL 设置
- 统一所有 provider 的 HttpClient 实例

## Decisions

### D1: serve 认证 — 自动生成随机 API key

启动时用 `RandomNumberGenerator.GetBytes(32)` 生成 256-bit key，转为 Base64 打印到 console。请求需携带 `Authorization: Bearer <key>`，否则返回 401。

替代方案：`--api-key` 参数允许用户指定 — 增加灵活性但也增加了误用风险（硬编码在脚本中）。当前保持简单，自动生成就够用。

### D2: CORS 策略 — 拒绝带 Origin 头的请求

检查请求的 `Origin` header，存在则返回 403。这比设置 `Access-Control-Allow-Origin: null` 更直接，完全阻止浏览器跨域请求。

### D3: Chromium 密钥清零方式

使用 `CryptographicOperations.ZeroMemory()` 而非 `Array.Clear()`。前者是 .NET 推荐的安全清零方法，可防止编译器优化移除清零操作。

### D4: CopilotProvider StoredToken 封装

将 `StoredToken` 从 public property 改为 private field。外部调用方（SettingsWindow）通过新方法 `SetOAuthToken(string)` 设置 token，通过 `FetchAsync` 内部读取。不暴露 getter。

### D5: CursorProvider HttpClient 复用

移除 `FetchAsync` 中每次新建的 `HttpClient` + `HttpClientHandler`，改用类级别 static HttpClient（与其他 provider 一致）。Cookie 通过 `HttpRequestMessage.Headers` 设置，不使用 CookieContainer。

### D6: CopilotProvider 每请求 headers

不再修改 static HttpClient 的 `DefaultRequestHeaders`，改为在每个 `HttpRequestMessage` 上设置 `Authorization` 和 `User-Agent`。

## Risks / Trade-offs

- [每次启动 API key 不同，集成工具需要动态获取] → 当前 serve 主要用于调试和本地集成，可接受。后续可加 `--api-key` 参数支持固定 key。
- [拒绝 Origin 头可能影响合法的本地工具] → 本地工具通常不发送 Origin 头，只有浏览器跨域请求才会带。风险极低。
- [CryptographicOperations.ZeroMemory 在 .NET runtime 特定情况下可能被跳过] → 这是 .NET 中可用的最佳实践，已足够。
