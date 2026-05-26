## 1. CLI serve 安全加固

- [x] 1.1 Program.cs: 启动时用 `RandomNumberGenerator.GetBytes(32)` 生成 API key，Base64 编码后打印到控制台
- [x] 1.2 Program.cs: 每个请求验证 `Authorization: Bearer <key>`，无效返回 401 `{"error":"Unauthorized"}`
- [x] 1.3 Program.cs: 检查 `Origin` header，存在则返回 403 `{"error":"Forbidden"}`
- [x] 1.4 Program.cs: 异常时返回通用消息 500 `{"error":"Internal server error"}`，不暴露 ex.Message

## 2. 内存安全加固

- [x] 2.1 ChromiumCookieImporterBase.cs: `ImportCookiesAsync` 的 finally 块中调用 `CryptographicOperations.ZeroMemory(encryptionKey)` 清零 AES 密钥
- [x] 2.2 CopilotProvider.cs: `StoredToken` 从 public property 改为 private field，新增 `SetOAuthToken(string)` 方法

## 3. 网络与 RPC 加固

- [x] 3.1 CodexRpcClient.cs: `GetAppServerPortAsync` 中验证端口范围在 1024-65535，超范围返回 null
- [x] 3.2 CursorProvider.cs: 移除 `FetchAsync` 中每次新建的 HttpClient/HttpClientHandler，改用 static HttpClient，cookie 通过 request header 设置
- [x] 3.3 CopilotProvider.cs: Authorization 和 User-Agent 改为在 HttpRequestMessage 上设置，不再修改 static HttpClient 的 DefaultRequestHeaders

## 4. 低优先级改进

- [x] 4.1 ChromiumCookieImporterBase.cs: v20 cookie 解密失败时返回空字符串前记录 Debug 日志提示 app-bound encryption
