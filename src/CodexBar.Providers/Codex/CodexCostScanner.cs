using System.Text.Json;
using CodexBar.Core.Models;

namespace CodexBar.Providers.Codex;

public static class CodexCostScanner
{
    public static async Task<CostSummary> ScanAsync(CancellationToken ct = default)
    {
        var sessionsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "sessions");
        if (!Directory.Exists(sessionsDir))
            return new CostSummary();

        var cutoff = DateTime.UtcNow.AddDays(-30);
        var summary = new CostSummary();

        foreach (var file in Directory.EnumerateFiles(sessionsDir, "*.jsonl", SearchOption.AllDirectories))
        {
            if (File.GetLastWriteTimeUtc(file) < cutoff) continue;

            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("cost", out var costEl) && costEl.ValueKind == JsonValueKind.Number)
                        summary.TotalCost += costEl.GetDouble();

                    if (root.TryGetProperty("input_tokens", out var inputEl) && inputEl.ValueKind == JsonValueKind.Number)
                        summary.InputTokens += inputEl.GetInt64();

                    if (root.TryGetProperty("output_tokens", out var outputEl) && outputEl.ValueKind == JsonValueKind.Number)
                        summary.OutputTokens += outputEl.GetInt64();
                }
                catch { /* skip malformed lines */ }
            }
        }

        return summary;
    }
}

public sealed class CostSummary
{
    public double TotalCost { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
}
