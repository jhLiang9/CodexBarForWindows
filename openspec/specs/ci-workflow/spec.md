## ADDED Requirements

### Requirement: PR 和 push 自动构建
当 push 到 main 分支或创建 PR 时，GitHub Actions SHALL 自动执行 `dotnet build src/CodexBar.sln`。构建失败时 SHALL 阻止 PR 合并。

#### Scenario: PR 构建成功
- **WHEN** 开发者创建 PR 到 main
- **THEN** CI 工作流触发，在 windows-latest runner 上执行 dotnet build，构建成功

#### Scenario: PR 构建失败
- **WHEN** PR 中的代码导致编译错误
- **THEN** CI 工作流标记为失败，GitHub 阻止合并

### Requirement: 自动运行测试
CI 工作流 SHALL 在构建成功后执行 `dotnet test`，所有测试必须通过。

#### Scenario: 所有测试通过
- **WHEN** CI 工作流运行 dotnet test
- **THEN** 所有 12 个测试通过，CI 标记为成功

#### Scenario: 测试失败
- **WHEN** 任何测试失败
- **THEN** CI 标记为失败，显示失败测试详情
