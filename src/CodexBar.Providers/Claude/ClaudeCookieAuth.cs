using System.Text.Json;

namespace CodexBar.Providers.Claude;

/// <summary>
/// Uses browser cookies for anthropic.com to call the web usage API.
/// This is a stub implementation; actual cookie import will be wired up later
/// using the CookieImportService from CodexBar.Cookies.
/// </summary>
public sealed class ClaudeCookieAuth
{
    private static readonly Uri UsageApiUri = new("https://api.claude.ai/api/usage");

    public static async Task<OAuthUsageResult?> FetchUsageAsync(
        IReadOnlyDictionary<string, string> cookies,
        CancellationToken ct = default)
    {
        var cookieHeader = string.Join("; ", cookies.Select(kv => $"{kv.Key}={kv.Value}"));
        if (string.IsNullOrEmpty(cookieHeader))
            return null;

        using var client = SharedHttpClient.Instance;
        using var request = new HttpRequestMessage(HttpMethod.Get, UsageApiUri);
        request.Headers.Add("Cookie", cookieHeader);
        request.Headers.Add("User-Agent", "CodexBar/1.0");

        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        return ParseUsageResponse(json);
    }

    public static bool AreCookiesAvailable(IReadOnlyDictionary<string, string>? cookies)
    {
        return cookies is not null && cookies.Count > 0;
    }

    private static OAuthUsageResult? ParseUsageResponse(string json)
    {
        try
        {
            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var result = new OAuthUsageResult();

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
