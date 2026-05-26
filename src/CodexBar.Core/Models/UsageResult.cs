namespace CodexBar.Core.Models;

public sealed class UsageResult
{
    public required string ProviderId { get; init; }
    public required ProviderStatus Status { get; init; }
    public IReadOnlyList<MeterValue> Meters { get; init; } = [];
    public string? ErrorMessage { get; init; }
    public string? TierName { get; init; }
    public DateTime FetchedAt { get; init; } = DateTime.UtcNow;
    public string? SourceLabel { get; init; }
}
