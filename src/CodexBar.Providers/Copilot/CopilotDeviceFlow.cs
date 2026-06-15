using System.Net.Http.Headers;
using System.Text.Json;

namespace CodexBar.Providers.Copilot;

public static class CopilotDeviceFlow
{
    private static readonly HttpClient Http = new();

    public static async Task<DeviceFlowInit> StartFlowAsync(CancellationToken ct)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = "Iv1.b507a08c87ecfe98", // GitHub Copilot client ID
            ["scope"] = "user"
        });

        // Per-request header on the message — never mutate the shared static client's
        // DefaultRequestHeaders (accumulates across calls and races under concurrency).
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/device/code")
        {
            Content = content
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var response = await Http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        return new DeviceFlowInit(
            root.GetProperty("device_code").GetString()!,
            root.GetProperty("user_code").GetString()!,
            root.GetProperty("verification_uri").GetString()!,
            root.GetProperty("interval").GetInt32()
        );
    }

    public static async Task<string?> PollForTokenAsync(string deviceCode, int interval, CancellationToken ct)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = "Iv1.b507a08c87ecfe98",
            ["device_code"] = deviceCode,
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code"
        });

        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(interval * 1000, ct);
            var response = await Http.PostAsync("https://github.com/login/oauth/access_token", content, ct);
            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("access_token", out var token))
                return token.GetString();

            if (doc.RootElement.TryGetProperty("error", out var error))
            {
                var code = error.GetString();
                if (code == "authorization_pending") continue;
                if (code == "slow_down") { await Task.Delay(5000, ct); continue; }
                break; // expired or denied
            }
        }

        return null;
    }
}

public record DeviceFlowInit(string DeviceCode, string UserCode, string VerificationUri, int Interval);
