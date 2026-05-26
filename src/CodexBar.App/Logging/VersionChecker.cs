using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace CodexBar.App.Logging;

public static class VersionChecker
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static async Task<string?> CheckForNewVersionAsync()
    {
        try
        {
            var response = await Http.GetAsync("https://api.github.com/repos/nicepkg/CodexBar-For-Windows/releases/latest");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var latestTag = doc.RootElement.GetProperty("tag_name").GetString();
            if (latestTag == null) return null;

            var currentVersion = Assembly.GetExecutingAssembly().GetName().Version;
            if (currentVersion == null) return null;

            var current = $"{currentVersion.Major}.{currentVersion.Minor}.{currentVersion.Build}";
            if (latestTag.TrimStart('v') != current)
                return $"New version available: {latestTag}";
        }
        catch { }
        return null;
    }
}
