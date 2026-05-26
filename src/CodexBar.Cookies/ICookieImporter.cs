using System.Runtime.Versioning;

namespace CodexBar.Cookies;

/// <summary>
/// Imports cookies for a given domain from a specific browser.
/// </summary>
[SupportedOSPlatform("windows")]
public interface ICookieImporter
{
    Task<IReadOnlyList<CookieData>> ImportCookiesAsync(string domain, CancellationToken ct);
}
