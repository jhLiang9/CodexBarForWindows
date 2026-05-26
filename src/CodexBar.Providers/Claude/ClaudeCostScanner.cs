using System.Text.Json;

namespace CodexBar.Providers.Claude;

/// <summary>
/// Scans %USERPROFILE%\.claude\projects\**\*.jsonl for the last 30 days.
/// Each line is JSON with cost/token fields. Parses and sums up cost,
/// input_tokens, output_tokens. Returns a summary.
/// </summary>
public sealed class ClaudeCostScanner
{
    public static async Task<CostSummary> ScanLast30DaysAsync(CancellationToken ct = default)
    {
        var userProfile = Environment.GetEnvironmentVariable("USERPROFILE")
                          ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var projectsDir = Path.Combine(userProfile, ".claude", "projects");

        if (!Directory.Exists(projectsDir))
            return new CostSummary();

        var cutoff = DateTime.UtcNow.AddDays(-30);
        var summary = new CostSummary();
        var jsonlFiles = Directory.EnumerateFiles(projectsDir, "*.jsonl", SearchOption.AllDirectories);

        foreach (var file in jsonlFiles)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.LastWriteTimeUtc < cutoff)
                    continue;

                await ProcessJsonlFileAsync(file, cutoff, summary, ct);
            }
            catch (Exception)
            {
                // Skip files that can't be read or parsed
            }
        }

        return summary;
    }

    private static async Task ProcessJsonlFileAsync(
        string filePath,
        DateTime cutoff,
        CostSummary summary,
        CancellationToken ct)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(ct)) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;

                // Check timestamp to filter by date range
                if (root.TryGetProperty("timestamp", out var ts))
                {
                    var tsStr = ts.GetString();
                    if (tsStr is not null && DateTime.TryParse(tsStr, out var timestamp))
                    {
                        if (timestamp < cutoff)
                            continue;
                    }
                }

                // Accumulate cost
                if (root.TryGetProperty("cost", out var costEl))
                {
                    var cost = costEl.ValueKind == JsonValueKind.Number ? costEl.GetDouble() : 0;
                    summary.TotalCost += cost;
                }

                // Accumulate tokens
                if (root.TryGetProperty("input_tokens", out var inputEl)
                    && inputEl.ValueKind == JsonValueKind.Number)
                {
                    summary.InputTokens += inputEl.GetInt64();
                }

                if (root.TryGetProperty("output_tokens", out var outputEl)
                    && outputEl.ValueKind == JsonValueKind.Number)
                {
                    summary.OutputTokens += outputEl.GetInt64();
                }

                summary.LineCount++;
            }
            catch (Exception)
            {
                // Skip malformed lines
            }
        }
    }
}

public sealed class CostSummary
{
    public double TotalCost { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public int LineCount { get; set; }
    public long TotalTokens => InputTokens + OutputTokens;
}
