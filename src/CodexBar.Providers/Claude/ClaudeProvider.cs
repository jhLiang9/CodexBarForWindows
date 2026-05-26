using System.Text.Json;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;

namespace CodexBar.Providers.Claude;

/// <summary>
/// Claude provider that tracks session and weekly usage.
/// Tries sources in order: OAuth credentials → browser cookies → CLI fallback.
/// </summary>
public sealed class ClaudeProvider : IProvider
{
    private static readonly IReadOnlyList<MeterType> SupportedMeterTypes =
        [MeterType.Session, MeterType.Weekly];

    private static readonly IReadOnlyList<CredentialType> AcceptedCredentialTypes =
        [CredentialType.OAuthToken, CredentialType.BrowserCookies, CredentialType.CliPath];

    public string ProviderId => "claude";
    public string DisplayName => "Claude";
    public IReadOnlyList<MeterType> SupportedMeters => SupportedMeterTypes;
    public IReadOnlyList<CredentialType> AcceptedCredentials => AcceptedCredentialTypes;

    public async Task<UsageResult> FetchAsync(CancellationToken ct = default)
    {
        // Try OAuth first
        var oauthResult = await TryOAuthAsync(ct);
        if (oauthResult is not null)
            return oauthResult;

        // Try browser cookies
        var cookieResult = await TryCookiesAsync(ct);
        if (cookieResult is not null)
            return cookieResult;

        // Try CLI fallback
        var cliResult = await TryCliAsync(ct);
        if (cliResult is not null)
            return cliResult;

        // All sources failed
        return new UsageResult
        {
            ProviderId = ProviderId,
            Status = ProviderStatus.Error,
            ErrorMessage = "No credentials available. Configure OAuth, browser cookies, or install the Claude CLI.",
            SourceLabel = "none",
        };
    }

    private async Task<UsageResult?> TryOAuthAsync(CancellationToken ct)
    {
        var creds = ClaudeOAuthClient.LoadCredentials();
        if (creds is null)
            return null;

        // Attempt token refresh if expired
        if (creds.IsExpired && !string.IsNullOrEmpty(creds.RefreshToken))
        {
            var newTokens = await ClaudeTokenRefresh.RefreshAsync(creds.RefreshToken, ct);
            if (newTokens is not null)
            {
                await ClaudeTokenRefresh.TryPersistTokensAsync(newTokens, ct);
                creds = new OAuthCredentials
                {
                    AccessToken = newTokens.AccessToken,
                    RefreshToken = newTokens.RefreshToken,
                    ExpiresAt = newTokens.ExpiresAt,
                };
            }
        }

        var usage = await ClaudeOAuthClient.FetchUsageAsync(creds.AccessToken, ct);
        if (usage is null)
            return null;

        return BuildResult(usage.SessionUsed, usage.SessionLimit, usage.SessionResetsAt,
            usage.WeeklyUsed, usage.WeeklyLimit, usage.WeeklyResetsAt,
            usage.TierName, "oauth");
    }

    private async Task<UsageResult?> TryCookiesAsync(CancellationToken ct)
    {
        // Read cookies from the credential store if available
        using var store = OpenCredentialStore();
        if (store is null)
            return null;

        var cookieJson = store.LoadCredential(ProviderId, "browser_cookies");
        if (string.IsNullOrEmpty(cookieJson))
            return null;

        IReadOnlyDictionary<string, string>? cookies;
        try
        {
            cookies = JsonSerializer.Deserialize<Dictionary<string, string>>(cookieJson);
            if (cookies is null || cookies.Count == 0)
                return null;
        }
        catch (Exception)
        {
            return null;
        }

        var usage = await ClaudeCookieAuth.FetchUsageAsync(cookies, ct);
        if (usage is null)
            return null;

        return BuildResult(usage.SessionUsed, usage.SessionLimit, usage.SessionResetsAt,
            usage.WeeklyUsed, usage.WeeklyLimit, usage.WeeklyResetsAt,
            usage.TierName, "cookies");
    }

    private async Task<UsageResult?> TryCliAsync(CancellationToken ct)
    {
        var result = await ClaudeCliFallback.FetchUsageAsync(ct);
        if (result is null)
            return null;

        return BuildResult(result.SessionUsed, result.SessionLimit, result.SessionResetsAt,
            result.WeeklyUsed, result.WeeklyLimit, result.WeeklyResetsAt,
            result.TierName, "cli");
    }

    private UsageResult BuildResult(
        double sessionUsed, double sessionLimit, DateTime sessionResetsAt,
        double weeklyUsed, double weeklyLimit, DateTime weeklyResetsAt,
        string? tierName, string sourceLabel)
    {
        var meters = new List<MeterValue>();

        if (sessionLimit > 0)
        {
            meters.Add(new MeterValue
            {
                Type = MeterType.Session,
                Used = sessionUsed,
                Limit = sessionLimit,
                ResetsAt = sessionResetsAt != default ? sessionResetsAt : null,
                Label = "Session",
            });
        }

        if (weeklyLimit > 0)
        {
            meters.Add(new MeterValue
            {
                Type = MeterType.Weekly,
                Used = weeklyUsed,
                Limit = weeklyLimit,
                ResetsAt = weeklyResetsAt != default ? weeklyResetsAt : null,
                Label = "Weekly",
            });
        }

        return new UsageResult
        {
            ProviderId = ProviderId,
            Status = ProviderStatus.Ok,
            Meters = meters,
            TierName = tierName,
            SourceLabel = sourceLabel,
        };
    }

    private static CredentialStore? OpenCredentialStore()
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dbPath = Path.Combine(appData, "CodexBar", "credentials.db");
            return new CredentialStore(dbPath);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
