namespace CodexBar.Core.Models;

public sealed class MeterValue
{
    public required MeterType Type { get; init; }
    public required double Used { get; init; }
    public required double Limit { get; init; }
    public DateTime? ResetsAt { get; init; }
    public string? Label { get; init; }

    public double Percentage => Limit > 0 ? Used / Limit * 100.0 : 0;
    public double Remaining => Math.Max(0, Limit - Used);
    public string ResetLabel => ResetsAt.HasValue ? FormatDuration(ResetsAt.Value - DateTime.UtcNow) : "";

    private static string FormatDuration(TimeSpan span)
    {
        if (span.TotalDays >= 1) return $"Resets in {(int)span.TotalDays}d {span.Hours}h";
        if (span.TotalHours >= 1) return $"Resets in {(int)span.TotalHours}h {span.Minutes}m";
        return $"Resets in {span.Minutes}m";
    }
}
