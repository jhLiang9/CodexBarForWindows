using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace CodexBar.Cookies;

/// <summary>
/// Base class for Chromium-based browser cookie importers (Chrome, Edge).
/// Handles the common pattern of copying the locked SQLite database, reading the
/// AES-GCM key from Local State, and decrypting cookie values.
/// </summary>
[SupportedOSPlatform("windows")]
public abstract class ChromiumCookieImporterBase : ICookieImporter
{
    /// <summary>
    /// Full path to the browser's Cookies SQLite file, e.g.
    /// %LOCALAPPDATA%\Google\Chrome\User Data\Default\Cookies
    /// </summary>
    protected abstract string CookieDatabasePath { get; }

    /// <summary>
    /// Full path to the browser's Local State JSON file (in the User Data directory).
    /// </summary>
    protected abstract string LocalStatePath { get; }

    public async Task<IReadOnlyList<CookieData>> ImportCookiesAsync(string domain, CancellationToken ct)
    {
        var tempDbPath = await CopyDatabaseToTempAsync(ct);
        byte[]? encryptionKey = null;
        try
        {
            encryptionKey = await GetEncryptionKeyAsync(ct);
            return ReadCookies(tempDbPath, domain, encryptionKey);
        }
        finally
        {
            // encryptionKey stays null if GetEncryptionKeyAsync threw before assignment (e.g.
            // browser not installed). Guarding avoids an NRE that would mask the real error.
            if (encryptionKey is not null)
            {
                CryptographicOperations.ZeroMemory(encryptionKey);
            }
            if (File.Exists(tempDbPath))
            {
                File.Delete(tempDbPath);
            }
        }
    }

    private async Task<string> CopyDatabaseToTempAsync(CancellationToken ct)
    {
        if (!File.Exists(CookieDatabasePath))
        {
            throw new FileNotFoundException(
                $"Cookie database not found at {CookieDatabasePath}. Is the browser installed?",
                CookieDatabasePath);
        }

        var tempPath = Path.Combine(Path.GetTempPath(), $"cookies_{Guid.NewGuid():N}.db");
        using var source = File.Open(CookieDatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var dest = File.Create(tempPath);
        await source.CopyToAsync(dest, ct);

        return tempPath;
    }

    private async Task<byte[]> GetEncryptionKeyAsync(CancellationToken ct)
    {
        if (!File.Exists(LocalStatePath))
        {
            throw new FileNotFoundException(
                $"Local State file not found at {LocalStatePath}.",
                LocalStatePath);
        }

        var json = await File.ReadAllTextAsync(LocalStatePath, ct);
        using var doc = JsonDocument.Parse(json);
        var encryptedKeyB64 = doc.RootElement
            .GetProperty("os_crypt")
            .GetProperty("encrypted_key")
            .GetString()
            ?? throw new InvalidOperationException("encrypted_key was null in Local State.");

        // The key is base64-encoded. After decoding, the first 5 bytes are the "DPAPI" prefix.
        var encryptedKey = Convert.FromBase64String(encryptedKeyB64);
        var keyWithoutPrefix = encryptedKey[5..]; // strip "DPAPI" prefix

        // DPAPI-decrypt to get the raw AES-256-GCM key.
        var aesKey = ProtectedData.Unprotect(keyWithoutPrefix, null, DataProtectionScope.CurrentUser);
        return aesKey;
    }

    private static List<CookieData> ReadCookies(string dbPath, string domain, byte[] encryptionKey)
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
            SELECT name, encrypted_value, host_key, path, expires_utc
            FROM cookies
            WHERE host_key LIKE '%' || @domain || '%'";

        cmd.Parameters.AddWithValue("@domain", domain);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var hostKey = reader.GetString(2);
            var path = reader.IsDBNull(3) ? "/" : reader.GetString(3);
            var expiresMicroseconds = reader.IsDBNull(4) ? (long?)null : reader.GetInt64(4);

            DateTime? expiresAt = null;
            if (expiresMicroseconds.HasValue && expiresMicroseconds.Value != 0)
            {
                // Chromium stores dates as microseconds since 1601-01-01 (Windows FILETIME epoch).
                var ticks = expiresMicroseconds.Value * 10; // microseconds to 100-nanosecond ticks
                try
                {
                    expiresAt = DateTime.FromFileTimeUtc(ticks);
                }
                catch (ArgumentOutOfRangeException)
                {
                    expiresAt = null;
                }
            }

            var encryptedValue = GetBytes(reader, 1);
            var decryptedValue = DecryptCookieValue(encryptedValue, encryptionKey);

            results.Add(new CookieData
            {
                Name = name,
                Value = decryptedValue,
                Domain = hostKey,
                Path = path,
                ExpiresAt = expiresAt,
            });
        }

        return results;
    }

    private static byte[] GetBytes(SqliteDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal))
        {
            return [];
        }

        var size = reader.GetBytes(ordinal, 0, null, 0, 0);
        var buffer = new byte[size];
        reader.GetBytes(ordinal, 0, buffer, 0, (int)size);
        return buffer;
    }

    private static string DecryptCookieValue(byte[] encryptedValue, byte[] aesKey)
    {
        if (encryptedValue.Length == 0)
        {
            return string.Empty;
        }

        // Modern Chromium (v80+) uses AES-256-GCM with a "v10" or "v20" prefix (3 bytes),
        // followed by a 12-byte nonce, then the ciphertext.
        // v10 = standard AES-GCM; v20 = encryption with app-bound key (newer).
        // We handle v10 here.
        var prefix = Encoding.ASCII.GetString(encryptedValue, 0, 3);
        if (prefix is not ("v10" or "v20"))
        {
            // Older format or plaintext — try to return as UTF-8.
            try
            {
                return Encoding.UTF8.GetString(encryptedValue);
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
        }

        if (encryptedValue.Length < 15) // 3 (prefix) + 12 (nonce)
        {
            return string.Empty;
        }

        var nonce = encryptedValue[3..15];           // 12-byte nonce
        var ciphertext = encryptedValue[15..];         // rest is ciphertext + 16-byte tag

        try
        {
            var plaintext = DecryptAesGcm(aesKey, nonce, ciphertext);
            return Encoding.UTF8.GetString(plaintext);
        }
        catch (CryptographicException)
        {
            if (prefix == "v20")
                System.Diagnostics.Debug.WriteLine("CodexBar: v20 cookie decryption failed — app-bound encryption is not supported");
            return string.Empty;
        }
    }

    private static byte[] DecryptAesGcm(byte[] key, byte[] nonce, byte[] ciphertext)
    {
        // AES-GCM: the ciphertext includes the 16-byte authentication tag at the end.
        var plaintext = new byte[ciphertext.Length - 16];
        var tag = ciphertext[^16..];
        var ciphertextOnly = ciphertext[..^16];

        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, ciphertextOnly, tag, plaintext, null);

        return plaintext;
    }
}
