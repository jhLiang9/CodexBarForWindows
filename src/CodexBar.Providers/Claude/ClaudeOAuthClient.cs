using System.Net.Http.Headers;
using System.Text.Json;

namespace CodexBar.Providers.Claude;

/// <summary>
/// Reads OAuth credentials from %USERPROFILE%\.claude\credentials and calls
/// the Anthropic usage API to retrieve session and weekly limits.
/// </summary>
public sealed class ClaudeOAuthClient
{
    private static readonly Uri UsageApiUri = new("https://api.claude.ai/api/usage");

    public static async Task<OAuthUsageResult?> FetchUsageAsync(string accessToken, CancellationToken ct = default)
    {
        using var client = SharedHttpClient.Instance;
        using var request = new HttpRequestMessage(HttpMethod.Get, UsageApiUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("User-Agent", "CodexBar/1.0");

        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        return ParseUsageResponse(json);
    }

    public static OAuthCredentials? LoadCredentials()
    {
        var credPath = ClaudeTokenRefresh.GetCredentialsPath();
        if (!File.Exists(credPath))
            return null;

        try
        {
            var json = File.ReadAllText(credPath);
            var root = JsonSerializer.Deserialize<JsonElement>(json);

            if (!root.TryGetProperty("claude_ai_oauth", out var oauthNode))
                return null;

            var oauth = oauthNode;
            var accessToken = oauth.TryGetProperty("access_token", out var at) ? at.GetString() : null;
            var refreshToken = oauth.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;

            if (accessToken is null)
                return null;

            DateTime expiresAt = default;
            if (oauth.TryGetProperty("expires_at", out var ea))
            {
                var eaStr = ea.GetString();
                if (eaStr is not null && DateTime.TryParse(eaStr, out var parsedExpiresAt))
                    expiresAt = parsedExpiresAt;
            }

            return new OAuthCredentials
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken ?? "",
                ExpiresAt = expiresAt,
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static OAuthUsageResult? ParseUsageResponse(string json)
    {
        try
        {
            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var result = new OAuthUsageResult();

            // Session usage
            if (root.TryGetProperty("session", out var session))
            {
                result.SessionUsed = session.TryGetProperty("used", out var su) ? su.GetDouble() : 0;
                result.SessionLimit = session.TryGetProperty("limit", out var sl) ? sl.GetDouble() : 0;
                if (session.TryGetProperty("resets_at", out var sr))
                {
                    var srStr = sr.GetString();
                    if (srStr is not null && DateTime.TryParse(srStr, out var sessionResetsAt))
                        result.SessionResetsAt = sessionResetsAt;
                }
            }

            // Weekly usage
            if (root.TryGetProperty("weekly", out var weekly))
            {
                result.WeeklyUsed = weekly.TryGetProperty("used", out var wu) ? wu.GetDouble() : 0;
                result.WeeklyLimit = weekly.TryGetProperty("limit", out var wl) ? wl.GetDouble() : 0;
                if (weekly.TryGetProperty("resets_at", out var wr))
                {
                    var wrStr = wr.GetString();
                    if (wrStr is not null && DateTime.TryParse(wrStr, out var weeklyResetsAt))
                        result.WeeklyResetsAt = weeklyResetsAt;
                }
            }

            // Tier name (e.g. "pro", "max")
            if (root.TryGetProperty("tier", out var tier))
            {
                result.TierName = tier.GetString();
            }

            return result;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

public sealed class OAuthCredentials
{
    public string AccessToken { get; init; } = "";
    public string RefreshToken { get; init; } = "";
    public DateTime ExpiresAt { get; init; }
    public bool IsExpired => ExpiresAt == default || ExpiresAt <= DateTime.UtcNow;
}

public sealed class OAuthUsageResult
{
    public double SessionUsed { get; set; }
    public double SessionLimit { get; set; }
    public DateTime SessionResetsAt { get; set; }
    public double WeeklyUsed { get; set; }
    public double WeeklyLimit { get; set; }
    public DateTime WeeklyResetsAt { get; set; }
    public string? TierName { get; set; }
}
