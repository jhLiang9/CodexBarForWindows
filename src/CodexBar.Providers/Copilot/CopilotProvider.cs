using System.Text.Json;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;
using CodexBar.Core.Storage;

namespace CodexBar.Providers.Copilot;

public sealed class CopilotProvider : IProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public string ProviderId => "copilot";
    public string DisplayName => "Copilot";
    public IReadOnlyList<MeterType> SupportedMeters => [MeterType.Session];
    public IReadOnlyList<CredentialType> AcceptedCredentials => [CredentialType.OAuthToken];

    public async Task<UsageResult> FetchAsync(CancellationToken ct = default)
    {
        // Try stored OAuth token first, then gh CLI fallback
        var token = await GetTokenAsync(ct);
        if (token == null)
            return new UsageResult
            {
                ProviderId = ProviderId,
                Status = ProviderStatus.Error,
                ErrorMessage = "Not authorized. Enable Copilot in Settings to start device flow."
            };

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/copilot_internal/user");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            request.Headers.UserAgent.ParseAdd("CodexBar/1.0");

            var response = await Http.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return new UsageResult
                {
                    ProviderId = ProviderId,
                    Status = ProviderStatus.Error,
                    ErrorMessage = "Token expired or revoked. Re-authorize in Settings."
                };

            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return CopilotResponseParser.ParseResponse(json, ProviderId);
        }
        catch (Exception ex)
        {
            return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Error, ErrorMessage = ex.Message };
        }
    }

    private async Task<string?> GetTokenAsync(CancellationToken ct)
    {
        // 1. Check stored OAuth token (injected externally from CredentialStore)
        if (_storedToken != null) return _storedToken;

        // 2. Try loading from CredentialStore directly
        var storedToken = LoadTokenFromStore();
        if (storedToken != null)
        {
            _storedToken = storedToken;
            return storedToken;
        }

        // 3. Fallback: gh CLI token
        return await CopilotGhFallback.ReadGhTokenAsync(ct);
    }

    private static string? LoadTokenFromStore()
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dbPath = Path.Combine(appData, "CodexBar", "credentials.db");
            using var store = new CredentialStore(dbPath);
            return store.LoadCredential("copilot", "OAuthToken");
        }
        catch { return null; }
    }

    private string? _storedToken;

    public void SetOAuthToken(string token) => _storedToken = token;
}
