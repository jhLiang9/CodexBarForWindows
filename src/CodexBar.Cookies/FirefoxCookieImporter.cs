using System.Runtime.Versioning;
using Microsoft.Data.Sqlite;

namespace CodexBar.Cookies;

/// <summary>
/// Imports cookies from Mozilla Firefox.
/// Firefox stores cookies in plaintext in recent versions (the values are not DPAPI-encrypted).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class FirefoxCookieImporter : ICookieImporter
{
    public Task<IReadOnlyList<CookieData>> ImportCookiesAsync(string domain, CancellationToken ct)
    {
        var profilesDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Mozilla", "Firefox", "Profiles");

        if (!Directory.Exists(profilesDir))
        {
            throw new DirectoryNotFoundException(
                $"Firefox profiles directory not found at {profilesDir}. Is Firefox installed?");
        }

        // Find the default-release profile directory.
        var profileDir = Directory
            .GetDirectories(profilesDir, "*.default-release")
            .FirstOrDefault()
            ?? throw new DirectoryNotFoundException(
                $"No default-release Firefox profile found in {profilesDir}.");

        var cookieDbPath = Path.Combine(profileDir, "cookies.sqlite");

        if (!File.Exists(cookieDbPath))
        {
            throw new FileNotFoundException(
                $"Firefox cookie database not found at {cookieDbPath}.",
                cookieDbPath);
        }

        // Copy to temp to avoid locking issues if Firefox is running.
        var tempPath = Path.Combine(Path.GetTempPath(), $"ff_cookies_{Guid.NewGuid():N}.sqlite");
        using (var source = File.Open(cookieDbPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var dest = File.Create(tempPath))
        {
            source.CopyTo(dest);
        }

        try
        {
            var results = ReadCookies(tempPath, domain);
            return Task.FromResult<IReadOnlyList<CookieData>>(results);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static List<CookieData> ReadCookies(string dbPath, string domain)
    {
        var results = new List<CookieData>();
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadOnly,
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT name, value, host, path, expiry
            FROM moz_cookies
            WHERE host LIKE '%' || @domain || '%'";

        cmd.Parameters.AddWithValue("@domain", domain);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var value = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            var host = reader.GetString(2);
            var path = reader.IsDBNull(3) ? "/" : reader.GetString(3);
            var expirySeconds = reader.IsDBNull(4) ? (long?)null : reader.GetInt64(4);

            DateTime? expiresAt = null;
            if (expirySeconds.HasValue && expirySeconds.Value != 0)
            {
                // Firefox stores expiry as seconds since Unix epoch.
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(expirySeconds.Value).UtcDateTime;
            }

            results.Add(new CookieData
            {
                Name = name,
                Value = value,
                Domain = host,
                Path = path,
                ExpiresAt = expiresAt,
            });
        }

        return results;
    }
}
