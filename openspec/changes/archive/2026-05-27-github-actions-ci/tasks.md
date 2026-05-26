## 1. CI 工作流

- [x] 1.1 创建 `.github/workflows/ci.yml`：触发条件为 push to main + PR，使用 windows-latest runner，安装 .NET 8 SDK，执行 dotnet build 和 dotnet test

## 2. Release 工作流

- [x] 2.1 创建 `.github/workflows/release.yml`：触发条件为 v*.*.* tag，使用 windows-latest runner，dotnet publish CodexBar.App 和 CodexBar.CLI，创建 GitHub Release 并上传 exe
