## Why

项目已推送到 GitHub，但缺少 CI/CD 自动化。每次代码变更需要手动构建、测试和发布。需要 GitHub Actions 工作流来自动化构建验证、测试运行和 Release 发布，确保代码质量并在打 tag 时自动生成可分发的单文件 exe。

## What Changes

- **CI 工作流**：push/PR 到 main 时自动执行 `dotnet build` + `dotnet test`，确保代码不编译失败且测试通过
- **Release 工作流**：打 tag（如 `v1.0.0`）时自动构建 CodexBar.App 和 CodexBar.CLI 的单文件 exe，创建 GitHub Release 并上传 artifact
- **构建矩阵**：针对 `win-x64` 目标发布自包含单文件（项目已配置 PublishSingleFile + SelfContained）

## Capabilities

### New Capabilities
- `ci-workflow`: PR/push 时的自动构建和测试验证
- `release-workflow`: 打 tag 时自动发布单文件 exe 到 GitHub Releases

### Modified Capabilities
（无已有 spec 需要修改）

## Impact

- 新增 `.github/workflows/ci.yml` — CI 工作流文件
- 新增 `.github/workflows/release.yml` — Release 工作流文件
- 无代码变更，仅基础设施
