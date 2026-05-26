using Microsoft.Data.Sqlite;

namespace CodexBar.Core.Storage;

public sealed class CredentialStore : IDisposable
{
    private readonly SqliteConnection _connection;

    public CredentialStore(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath)!;
        Directory.CreateDirectory(dir);
        _connection = new SqliteConnection($"Data Source={dbPath}");
        _connection.Open();
        InitSchema();
    }

    private void InitSchema()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS credentials (
                provider_id TEXT NOT NULL,
                credential_type TEXT NOT NULL,
                encrypted_value BLOB NOT NULL,
                updated_at TEXT NOT NULL DEFAULT (datetime('now')),
                PRIMARY KEY (provider_id, credential_type)
            );
            CREATE TABLE IF NOT EXISTS provider_state (
                provider_id TEXT PRIMARY KEY,
                enabled INTEGER NOT NULL DEFAULT 0,
                settings TEXT
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public void SaveCredential(string providerId, string credentialType, string plaintext)
    {
        var encrypted = DpapiHelper.Encrypt(plaintext);
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO credentials (provider_id, credential_type, encrypted_value, updated_at)
            VALUES ($pid, $ctype, $enc, datetime('now'))
            ON CONFLICT(provider_id, credential_type) DO UPDATE SET
                encrypted_value = $enc, updated_at = datetime('now')
            """;
        cmd.Parameters.AddWithValue("$pid", providerId);
        cmd.Parameters.AddWithValue("$ctype", credentialType);
        cmd.Parameters.AddWithValue("$enc", encrypted);
        cmd.ExecuteNonQuery();
    }

    public string? LoadCredential(string providerId, string credentialType)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT encrypted_value FROM credentials WHERE provider_id = $pid AND credential_type = $ctype";
        cmd.Parameters.AddWithValue("$pid", providerId);
        cmd.Parameters.AddWithValue("$ctype", credentialType);
        var result = cmd.ExecuteScalar();
        if (result is byte[] encrypted)
            return DpapiHelper.Decrypt(encrypted);
        return null;
    }

    public void DeleteCredential(string providerId, string credentialType)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "DELETE FROM credentials WHERE provider_id = $pid AND credential_type = $ctype";
        cmd.Parameters.AddWithValue("$pid", providerId);
        cmd.Parameters.AddWithValue("$ctype", credentialType);
        cmd.ExecuteNonQuery();
    }

    public void SetProviderEnabled(string providerId, bool enabled)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO provider_state (provider_id, enabled) VALUES ($pid, $enabled)
            ON CONFLICT(provider_id) DO UPDATE SET enabled = $enabled
            """;
        cmd.Parameters.AddWithValue("$pid", providerId);
        cmd.Parameters.AddWithValue("$enabled", enabled ? 1 : 0);
        cmd.ExecuteNonQuery();
    }

    public bool IsProviderEnabled(string providerId)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT enabled FROM provider_state WHERE provider_id = $pid";
        cmd.Parameters.AddWithValue("$pid", providerId);
        var result = cmd.ExecuteScalar();
        return result is long l && l == 1;
    }

    public void SetProviderSettings(string providerId, string settingsJson)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO provider_state (provider_id, enabled, settings) VALUES ($pid, 0, $settings)
            ON CONFLICT(provider_id) DO UPDATE SET settings = $settings
            """;
        cmd.Parameters.AddWithValue("$pid", providerId);
        cmd.Parameters.AddWithValue("$settings", settingsJson);
        cmd.ExecuteNonQuery();
    }

    public string? GetProviderSettings(string providerId)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT settings FROM provider_state WHERE provider_id = $pid";
        cmd.Parameters.AddWithValue("$pid", providerId);
        return cmd.ExecuteScalar() as string;
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }
}
