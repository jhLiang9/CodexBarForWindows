using System.Text.Json;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;

namespace CodexBar.Providers.Gemini;

public sealed class GeminiProvider : IProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public string ProviderId => "gemini";
    public string DisplayName => "Gemini";
    public IReadOnlyList<MeterType> SupportedMeters => [MeterType.Session];
    public IReadOnlyList<CredentialType> AcceptedCredentials => [CredentialType.OAuthToken];

    public async Task<UsageResult> FetchAsync(CancellationToken ct = default)
    {
        var adcPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "gcloud", "application_default_credentials.json");

        if (!File.Exists(adcPath))
            return new UsageResult
            {
                ProviderId = ProviderId,
                Status = ProviderStatus.Error,
                ErrorMessage = "Run `gcloud auth application-default login` to set up Gemini"
            };

        try
        {
            var adcJson = await File.ReadAllTextAsync(adcPath, ct);
            using var adcDoc = JsonDocument.Parse(adcJson);
            var root = adcDoc.RootElement;

            var accessToken = root.GetProperty("access_token").GetString()!;
            var refreshToken = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;

            // Try refresh if needed
            if (root.TryGetProperty("token_expiry", out var expiry))
            {
                var expiryTime = expiry.GetDateTime();
                if (expiryTime <= DateTime.UtcNow && refreshToken != null)
                {
                    accessToken = await GeminiOAuth.RefreshTokenAsync(refreshToken, ct) ?? accessToken;
                }
            }

            Http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            // Fetch quota
            var quotaResponse = await Http.GetAsync("https://cloudcode.googleapis.com/v1/quota:retrieveUserQuota", ct);
            quotaResponse.EnsureSuccessStatusCode();
            var quotaJson = await quotaResponse.Content.ReadAsStringAsync(ct);

            var meters = GeminiQuotaParser.ParseQuota(quotaJson);

            // Fetch tier
            string? tier = null;
            try
            {
                var tierResponse = await Http.GetAsync("https://cloudcode.googleapis.com/v1/codeAssist:load", ct);
                if (tierResponse.IsSuccessStatusCode)
                {
                    var tierJson = await tierResponse.Content.ReadAsStringAsync(ct);
                    tier = GeminiQuotaParser.ParseTier(tierJson);
                }
            }
            catch { /* non-critical */ }

            return new UsageResult
            {
                ProviderId = ProviderId,
                Status = ProviderStatus.Ok,
                Meters = meters,
                TierName = tier,
                SourceLabel = "gcloud-adc"
            };
        }
        catch (Exception ex)
        {
            return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Error, ErrorMessage = ex.Message };
        }
    }
}
