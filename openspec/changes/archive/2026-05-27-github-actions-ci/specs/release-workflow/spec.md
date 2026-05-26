## ADDED Requirements

### Requirement: Tag 触发自动发布
当推送匹配 `v*.*.*` 格式的 tag 时，GitHub Actions SHALL 自动构建 Release 配置并创建 GitHub Release。

#### Scenario: 推送 v1.0.0 tag
- **WHEN** 开发者推送 tag `v1.0.0`
- **THEN** Release 工作流触发，在 windows-latest runner 上执行 dotnet publish

### Requirement: 发布单文件 exe
Release 工作流 SHALL 生成 CodexBar.App（CodexBar.exe）和 CodexBar.CLI（codexbar.exe）两个单文件 exe，并上传到 GitHub Release。

#### Scenario: Release 包含两个 exe
- **WHEN** Release 工作流完成
- **THEN** GitHub Release 页面包含 CodexBar.exe 和 codexbar.exe 两个可下载文件
