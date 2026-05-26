using System.Text.Json;
using CodexBar.Core.Models;
using CodexBar.Core.Providers;

namespace CodexBar.Providers.Codex;

public sealed class CodexProvider : IProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public string ProviderId => "codex";
    public string DisplayName => "Codex";
    public IReadOnlyList<MeterType> SupportedMeters => [MeterType.Session, MeterType.Weekly, MeterType.Credits];
    public IReadOnlyList<CredentialType> AcceptedCredentials => [CredentialType.CliPath];

    public async Task<UsageResult> FetchAsync(CancellationToken ct = default)
    {
        try
        {
            var result = await FetchViaRpcAsync(ct);
            if (result != null) return result;
        }
        catch { /* fall through to PTY */ }

        try
        {
            return await FetchViaCliAsync(ct);
        }
        catch (Exception ex)
        {
            return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Error, ErrorMessage = ex.Message };
        }
    }

    private async Task<UsageResult?> FetchViaRpcAsync(CancellationToken ct)
    {
        var port = await CodexRpcClient.GetAppServerPortAsync(ct);
        if (port == null) return null;

        var account = await CodexRpcClient.CallAsync(port.Value, "account/read", ct);
        var limits = await CodexRpcClient.CallAsync(port.Value, "account/rateLimits/read", ct);

        var meters = new List<MeterValue>();

        if (limits?.TryGetProperty("rateLimits", out var rateLimits) == true)
        {
            foreach (var limit in rateLimits.EnumerateArray())
            {
                var name = limit.TryGetProperty("name", out var n) ? n.GetString() : null;
                var used = limit.TryGetProperty("used", out var u) ? u.GetDouble() : 0;
                var limitVal = limit.TryGetProperty("limit", out var l) ? l.GetDouble() : 0;
                var resets = limit.TryGetProperty("resetsAt", out var r) ? r.GetDateTime() : (DateTime?)null;

                var meterType = name?.ToLowerInvariant() switch
                {
                    "session" => MeterType.Session,
                    "weekly" => MeterType.Weekly,
                    _ => (MeterType?)null
                };

                if (meterType != null)
                {
                    meters.Add(new MeterValue
                    {
                        Type = meterType.Value,
                        Used = used,
                        Limit = limitVal,
                        ResetsAt = resets
                    });
                }
            }
        }

        if (account?.TryGetProperty("credits", out var credits) == true)
        {
            var remaining = credits.TryGetProperty("remaining", out var cr) ? cr.GetDouble() : 0;
            var total = credits.TryGetProperty("total", out var ct2) ? ct2.GetDouble() : 0;
            meters.Add(new MeterValue { Type = MeterType.Credits, Used = total - remaining, Limit = total, Label = $"{remaining:F0} remaining" });
        }

        return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Ok, Meters = meters, SourceLabel = "codex-cli" };
    }

    private async Task<UsageResult> FetchViaCliAsync(CancellationToken ct)
    {
        var cliPath = CodexCliFinder.FindCodexCli();
        if (cliPath == null)
            return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Error, ErrorMessage = "Codex CLI not found on PATH" };

        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = cliPath,
            Arguments = "/status",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Failed to start codex CLI");

        var output = await process.StandardOutput.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        var meters = CodexStatusParser.ParseStatusOutput(output);
        return new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Ok, Meters = meters, SourceLabel = "codex-cli-pty" };
    }
}
