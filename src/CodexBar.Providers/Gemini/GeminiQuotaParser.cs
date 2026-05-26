using System.Text.Json;
using CodexBar.Core.Models;

namespace CodexBar.Providers.Gemini;

internal static class GeminiQuotaParser
{
    public static List<MeterValue> ParseQuota(string json)
    {
        var meters = new List<MeterValue>();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Parse quota metrics
        if (root.TryGetProperty("quotaMetrics", out var metrics))
        {
            foreach (var metric in metrics.EnumerateArray())
            {
                var name = metric.TryGetProperty("metric", out var m) ? m.GetString() : null;
                var used = metric.TryGetProperty("used", out var u) ? u.GetDouble() : 0;
                var limit = metric.TryGetProperty("limit", out var l) ? l.GetDouble() : 0;

                if (limit > 0)
                {
                    meters.Add(new MeterValue
                    {
                        Type = MeterType.Session,
                        Used = used,
                        Limit = limit,
                        Label = name
                    });
                }
            }
        }

        // Fallback: try top-level fields
        if (meters.Count == 0 && root.TryGetProperty("usage", out var usage) && root.TryGetProperty("limit", out var limitEl))
        {
            meters.Add(new MeterValue
            {
                Type = MeterType.Session,
                Used = usage.GetDouble(),
                Limit = limitEl.GetDouble()
            });
        }

        return meters;
    }

    public static string? ParseTier(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("tier", out var tier) ? tier.GetString() : null;
    }
}
