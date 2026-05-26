namespace CodexBar.Providers.Claude;

/// <summary>
/// Shared HttpClient singleton used by all Claude provider components.
/// Avoids socket exhaustion from creating new clients per request.
/// </summary>
internal sealed class SharedHttpClient
{
    public static readonly HttpClient Instance = new()
    {
        Timeout = TimeSpan.FromSeconds(30),
    };
}
