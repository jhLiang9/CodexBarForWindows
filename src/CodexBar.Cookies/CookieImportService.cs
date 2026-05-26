using System.Runtime.Versioning;

namespace CodexBar.Cookies;

/// <summary>
/// Routes cookie import requests to the correct browser-specific importer.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class CookieImportService
{
    public static Task<IReadOnlyList<CookieData>> ImportAsync(BrowserType browser, string domain, CancellationToken ct)
    {
        ICookieImporter importer = browser switch
        {
            BrowserType.Chrome  => new ChromeCookieImporter(),
            BrowserType.Edge    => new EdgeCookieImporter(),
            BrowserType.Firefox => new FirefoxCookieImporter(),
            _ => throw new ArgumentOutOfRangeException(nameof(browser), browser,
                $"Unsupported browser type: {browser}"),
        };

        return importer.ImportCookiesAsync(domain, ct);
    }
}
