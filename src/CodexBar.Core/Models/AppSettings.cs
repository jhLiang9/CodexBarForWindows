namespace CodexBar.Core.Models;

public sealed class AppSettings
{
    public const string DefaultPath = "settings.json";

    public int RefreshIntervalMinutes { get; set; } = 5;
    public bool AutoStart { get; set; }
    public bool MergeIcons { get; set; }
    public HashSet<string> EnabledProviders { get; set; } = [];

    public static readonly int[] ValidIntervals = [0, 1, 2, 5, 15];
}
