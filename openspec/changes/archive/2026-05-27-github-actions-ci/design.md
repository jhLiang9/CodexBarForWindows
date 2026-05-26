## Context

CodexBar for Windows 是一个 .NET 8 WPF 系统托盘应用，解决方案包含 6 个项目：
- CodexBar.Core / CodexBar.Cookies / CodexBar.Providers（类库）
- CodexBar.App（WPF 应用，win-x64，PublishSingleFile）
- CodexBar.CLI（控制台应用，win-x64，PublishSingleFile）
- CodexBar.Tests（xUnit 测试项目）

项目已配置 `PublishSingleFile=true`、`SelfContained=true`、`RuntimeIdentifier=win-x64`。

## Goals / Non-Goals

**Goals:**
- PR 和 push 到 main 时自动构建和测试
- 打 semver tag 时自动发布单文件 exe 到 GitHub Releases
- Release 包含 CodexBar.App（GUI）和 codexbar（CLI）两个 exe

**Non-Goals:**
- 跨平台构建（仅 Windows x64）
- 代码签名（后续考虑）
- 自动版本号生成（手动打 tag 控制）
- MSIX/MSI 安装包

## Decisions

### D1: CI 触发条件

- push 到 main 分支
- 所有 PR（任意分支）
- 不限定路径（项目小，全部触发）

### D2: Release 触发条件

- 推送匹配 `v*.*.*` 的 tag
- 使用 `softprops/action-gh-release` 创建 Release 并上传 artifacts

### D3: 构建使用 dotnet publish 而非 dotnet build

Release 工作流用 `dotnet publish -c Release` 生成单文件 exe。CI 工作流用 `dotnet build` 即可，不需要发布产物。

### D4: .NET SDK 版本

使用 `actions/setup-dotnet@v4`，安装 .NET 8 SDK。

## Risks / Trade-offs

- [DPAPI 测试在 Linux runner 上会失败] → CI runner 是 `ubuntu-latest`，DpapiTests 使用 Windows-only API。需要将 DPAPI 测试标记为 `[Fact(Skip = "Windows only")]` 或用条件编译。方案：CI 工作流使用 `windows-latest` runner 避免此问题。
- [自包含 exe 体积较大（~60MB）] → 暂时接受，后续可考虑 PublishTrimmed。
