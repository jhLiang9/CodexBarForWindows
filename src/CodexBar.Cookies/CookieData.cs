namespace CodexBar.Cookies;

/// <summary>
/// Represents a single browser cookie.
/// </summary>
public sealed class CookieData
{
    public required string Name { get; init; }
    public required string Value { get; init; }
    public required string Domain { get; init; }
    public required string Path { get; init; }
    public DateTime? ExpiresAt { get; init; }
}
