using System.Text.Json;

namespace CodexBar.Providers.Claude;

/// <summary>
/// Handles OAuth token refresh for the Claude provider.
/// The Claude CLI stores OAuth credentials in %USERPROFILE%\.claude\credentials.
/// </summary>
public sealed class ClaudeTokenRefresh
{
    private static readonly Uri TokenEndpoint = new("https://console.anthropic.com/v1/oauth/token");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly JsonSerializerOptions WriteOpts = new()
    {
        WriteIndented = true,
    };

    public static async Task<OAuthTokens?> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        using var client = SharedHttpClient.Instance;

        var body = new[]
        {
            new KeyValuePair<string, string>("grant_type", "refresh_token"),
            new KeyValuePair<string, string>("refresh_token", refreshToken),
        };

        using var content = new FormUrlEncodedContent(body);
        using var response = await client.PostAsync(TokenEndpoint, content, ct);

        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<OAuthTokens>(json, JsonOpts);
    }

    public static async Task<bool> TryPersistTokensAsync(OAuthTokens tokens, CancellationToken ct = default)
    {
        var credPath = GetCredentialsPath();
        var dir = Path.GetDirectoryName(credPath)!;
        Directory.CreateDirectory(dir);

        Dictionary<string, object> root;
        if (File.Exists(credPath))
        {
            var existing = await File.ReadAllTextAsync(credPath, ct);
            root = JsonSerializer.Deserialize<Dictionary<string, object>>(existing) ?? [];
        }
        else
        {
            root = [];
        }

        root["claude_ai_oauth"] = new
        {
            access_token = tokens.AccessToken,
            refresh_token = tokens.RefreshToken,
            token_type = "Bearer",
            expires_at = tokens.ExpiresAt,
        };

        var json = JsonSerializer.Serialize(root, WriteOpts);
        await File.WriteAllTextAsync(credPath, json, ct);
        return true;
    }

    public static string GetCredentialsPath()
    {
        var userProfile = Environment.GetEnvironmentVariable("USERPROFILE")
                          ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(userProfile, ".claude", "credentials");
    }
}

public sealed class OAuthTokens
{
    public string AccessToken { get; init; } = "";
    public string RefreshToken { get; init; } = "";
    public string TokenType { get; init; } = "Bearer";
    public DateTime ExpiresAt { get; init; }
    public bool IsExpired => ExpiresAt == default || ExpiresAt <= DateTime.UtcNow;
}
