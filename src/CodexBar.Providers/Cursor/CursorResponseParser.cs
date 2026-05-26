using System.Text.Json;
using CodexBar.Core.Models;

namespace CodexBar.Providers.Cursor;

internal static class CursorResponseParser
{
    public static UsageResult ParseResponse(string json, string providerId)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var meters = new List<MeterValue>();
        string? plan = null;

        if (root.TryGetProperty("plan", out var planEl))
            plan = planEl.GetString();

        // Parse usage metrics
        if (root.TryGetProperty("usage", out var usage))
        {
            var used = usage.TryGetProperty("used", out var u) ? u.GetDouble() : 0;
            var limit = usage.TryGetProperty("limit", out var l) ? l.GetDouble() : 0;
            if (limit > 0)
            {
                meters.Add(new MeterValue
                {
                    Type = MeterType.Session,
                    Used = used,
                    Limit = limit,
                    Label = plan != null ? $"{plan} plan" : null
                });
            }
        }

        // Parse billing reset
        if (root.TryGetProperty("billingResetAt", out var resetEl) && resetEl.ValueKind == JsonValueKind.String)
        {
            var resetTime = resetEl.GetDateTime();
            meters.Add(new MeterValue
            {
                Type = MeterType.Weekly,
                Used = 0,
                Limit = 1,
                ResetsAt = resetTime,
                Label = FormatBillingCountdown(resetTime)
            });
        }

        return new UsageResult
        {
            ProviderId = providerId,
            Status = ProviderStatus.Ok,
            Meters = meters,
            TierName = plan,
            SourceLabel = "web"
        };
    }

    private static string FormatBillingCountdown(DateTime resetTime)
    {
        var remaining = resetTime - DateTime.UtcNow;
        if (remaining.TotalDays >= 1) return $"Resets in {(int)remaining.TotalDays}d {remaining.Hours}h";
        if (remaining.TotalHours >= 1) return $"Resets in {(int)remaining.TotalHours}h {remaining.Minutes}m";
        return $"Resets in {remaining.Minutes}m";
    }
}
