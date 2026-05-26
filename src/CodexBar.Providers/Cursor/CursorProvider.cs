using System.Net;
using System.Text.Json;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;

namespace CodexBar.Providers.Cursor;

public sealed class CursorProvider : IProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public string ProviderId => "cursor";
    public string DisplayName => "Cursor";
    public IReadOnlyList<MeterType> SupportedMeters => [MeterType.Session, MeterType.Weekly];
    public IReadOnlyList<CredentialType> AcceptedCredentials => [CredentialType.BrowserCookies];

    public async Task<UsageResult> FetchAsync(CancellationToken ct = default)
    {
        // Cookie-based fetch — cookies are injected externally via SetCookies
        if (_cookies == null || _cookies.Count == 0)
            return new UsageResult
            {
                ProviderId = ProviderId,
                Status = ProviderStatus.Error,
                ErrorMessage = "No Cursor cookies configured. Import cookies in Settings."
            };

        try
        {
            var handler = new HttpClientHandler();
            var cookieContainer = new CookieContainer();
            foreach (var c in _cookies)
                cookieContainer.Add(new Cookie(c.Name, c.Value, c.Path, c.Domain));

            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };

            var request = new HttpRequestMessage(HttpMethod.Get, "https://api2.cursor.sh/usage");
            request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(c => $"{c.Name}={c.Value}")));

            var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            return CursorResponseParser.ParseResponse(json, ProviderId);
        }
        catch (Exception ex)
        {
            return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Error, ErrorMessage = ex.Message };
        }
    }

    private List<CookieData>? _cookies;

    public void SetCookies(List<CookieData> cookies) => _cookies = cookies;
}

public record CookieData(string Name, string Value, string Domain, string Path = "/", DateTime? ExpiresAt = null);
