using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CodexBar.Providers.Copilot;

[SupportedOSPlatform("windows")]
internal static class CopilotGhFallback
{
    public static async Task<string?> ReadGhTokenAsync(CancellationToken ct)
    {
        var hostsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "gh", "hosts.yml");

        if (!File.Exists(hostsPath)) return null;

        var content = await File.ReadAllTextAsync(hostsPath, ct);
        var oauthMatch = Regex.Match(content, @"oauth_token:\s*(\S+)");
        return oauthMatch.Success ? oauthMatch.Groups[1].Value : null;
    }
}
