using System.Diagnostics;
using System.Text.Json;

namespace CodexBar.Providers.Claude;

/// <summary>
/// When OAuth and cookies aren't available, runs the claude CLI as a process
/// to get usage info. Parses the structured output.
/// </summary>
public sealed class ClaudeCliFallback
{
    public static async Task<CliUsageResult?> FetchUsageAsync(CancellationToken ct = default)
    {
        var claudePath = FindClaudeExecutable();
        if (claudePath is null)
            return null;

        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = claudePath,
            Arguments = "usage --json",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(ct);
        var errorTask = process.StandardError.ReadToEndAsync(ct);

        using var registration = ct.Register(() =>
        {
            try { process.Kill(entireProcessTree: true); }
            catch { /* best effort */ }
        });

        await process.WaitForExitAsync(ct);

        var output = await outputTask;
        _ = await errorTask;

        if (process.ExitCode != 0)
            return null;

        return ParseOutput(output);
    }

    public static string? FindClaudeExecutable()
    {
        // Check common install locations for Claude CLI on Windows
        var paths = new[]
        {
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".claude", "local", "claude.exe"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "claude", "claude.exe"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "claude", "claude.exe"),
        };

        foreach (var p in paths)
        {
            if (File.Exists(p))
                return p;
        }

        // Try PATH lookup
        try
        {
            using var which = Process.Start(new ProcessStartInfo
            {
                FileName = "where",
                Arguments = "claude",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (which is not null)
            {
                var result = which.StandardOutput.ReadLine();
                which.WaitForExit(5000);
                if (which.ExitCode == 0 && !string.IsNullOrEmpty(result) && File.Exists(result))
                    return result;
            }
        }
        catch
        {
            // 'where' not available or claude not on PATH
        }

        return null;
    }

    private static CliUsageResult? ParseOutput(string output)
    {
        try
        {
            var doc = JsonDocument.Parse(output);
            var root = doc.RootElement;

            var result = new CliUsageResult();

            if (root.TryGetProperty("session", out var session))
            {
                result.SessionUsed = session.TryGetProperty("used", out var su) ? su.GetDouble() : 0;
                result.SessionLimit = session.TryGetProperty("limit", out var sl) ? sl.GetDouble() : 0;
                if (session.TryGetProperty("resets_at", out var sr))
                {
                    var srStr = sr.GetString();
                    if (srStr is not null && DateTime.TryParse(srStr, out var sessionResetsAt))
                        result.SessionResetsAt = sessionResetsAt;
                }
            }

            if (root.TryGetProperty("weekly", out var weekly))
            {
                result.WeeklyUsed = weekly.TryGetProperty("used", out var wu) ? wu.GetDouble() : 0;
                result.WeeklyLimit = weekly.TryGetProperty("limit", out var wl) ? wl.GetDouble() : 0;
                if (weekly.TryGetProperty("resets_at", out var wr))
                {
                    var wrStr = wr.GetString();
                    if (wrStr is not null && DateTime.TryParse(wrStr, out var weeklyResetsAt))
                        result.WeeklyResetsAt = weeklyResetsAt;
                }
            }

            if (root.TryGetProperty("tier", out var tier))
            {
                result.TierName = tier.GetString();
            }

            return result;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

public sealed class CliUsageResult
{
    public double SessionUsed { get; set; }
    public double SessionLimit { get; set; }
    public DateTime SessionResetsAt { get; set; }
    public double WeeklyUsed { get; set; }
    public double WeeklyLimit { get; set; }
    public DateTime WeeklyResetsAt { get; set; }
    public string? TierName { get; set; }
}
