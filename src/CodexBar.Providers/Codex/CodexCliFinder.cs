using System.Runtime.Versioning;

namespace CodexBar.Providers.Codex;

[SupportedOSPlatform("windows")]
internal static class CodexCliFinder
{
    public static string? FindCodexCli()
    {
        var paths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        foreach (var dir in paths)
        {
            var fullPath = Path.Combine(dir.Trim('"'), "codex.exe");
            if (File.Exists(fullPath)) return fullPath;
        }
        return null;
    }
}
