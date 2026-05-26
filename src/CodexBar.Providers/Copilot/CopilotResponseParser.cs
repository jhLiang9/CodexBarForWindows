using System.Text.Json;
using CodexBar.Core.Models;

namespace CodexBar.Providers.Copilot;

internal static class CopilotResponseParser
{
    public static UsageResult ParseResponse(string json, string providerId)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var meters = new List<MeterValue>();

        // Parse usage metrics if available
        if (root.TryGetProperty("usage", out var usage))
        {
            var used = usage.TryGetProperty("chat_used", out var cu) ? cu.GetDouble() : 0;
            var limit = usage.TryGetProperty("chat_limit", out var cl) ? cl.GetDouble() : 0;
            if (limit > 0)
                meters.Add(new MeterValue { Type = MeterType.Session, Used = used, Limit = limit, Label = "Chat" });
        }

        // Parse plan info
        string? plan = null;
        if (root.TryGetProperty("plan", out var planEl))
            plan = planEl.GetString();

        return new UsageResult
        {
            ProviderId = providerId,
            Status = ProviderStatus.Ok,
            Meters = meters,
            TierName = plan,
            SourceLabel = "api"
        };
    }
}
