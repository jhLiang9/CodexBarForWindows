## ADDED Requirements

### Requirement: API key 认证
CLI serve 命令 SHALL 在启动时生成随机 256-bit API key 并打印到控制台。每个 HTTP 请求 SHALL 验证 `Authorization: Bearer <key>` header，无有效 key 时返回 HTTP 401。

#### Scenario: 请求携带正确 API key
- **WHEN** 客户端发送带有正确 `Authorization: Bearer <key>` 的请求
- **THEN** serve 返回 200 和用量数据 JSON

#### Scenario: 请求未携带 API key
- **WHEN** 客户端发送不带 Authorization header 的请求
- **THEN** serve 返回 401 和 `{"error": "Unauthorized"}`

#### Scenario: 请求携带错误 API key
- **WHEN** 客户端发送带有错误 key 的请求
- **THEN** serve 返回 401 和 `{"error": "Unauthorized"}`

### Requirement: 阻止浏览器跨域请求
serve 命令 SHALL 拒绝所有携带 `Origin` header 的请求，返回 HTTP 403。

#### Scenario: 浏览器跨域请求被拒绝
- **WHEN** 请求包含 `Origin` header（来自浏览器跨域 fetch）
- **THEN** serve 返回 403 和 `{"error": "Forbidden"}`

#### Scenario: 无 Origin 头的请求正常处理
- **WHEN** 请求不包含 `Origin` header
- **THEN** 正常进行认证检查和数据返回

### Requirement: 隐藏内部错误细节
serve 命令 SHALL 在发生异常时返回通用错误消息 `{"error": "Internal server error"}`，不暴露异常类型、消息或堆栈跟踪。

#### Scenario: 内部异常返回通用消息
- **WHEN** 处理请求时发生未预期异常
- **THEN** 返回 HTTP 500 和 `{"error": "Internal server error"}`
