using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace CodexBar.Providers.Codex;

internal static class CodexRpcClient
{
    public static async Task<int?> GetAppServerPortAsync(CancellationToken ct)
    {
        var portFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "app-server-port");
        if (!File.Exists(portFile)) return null;
        var text = await File.ReadAllTextAsync(portFile, ct);
        return int.TryParse(text.Trim(), out var port) && port is >= 1024 and <= 65535 ? port : null;
    }

    public static async Task<JsonElement?> CallAsync(int port, string method, CancellationToken ct)
    {
        using var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", port, ct);
        using var stream = client.GetStream();

        var request = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method });
        var bytes = Encoding.UTF8.GetBytes(request + "\n");
        await stream.WriteAsync(bytes, ct);

        var buffer = new byte[4096];
        var read = await stream.ReadAsync(buffer, ct);
        var response = Encoding.UTF8.GetString(buffer, 0, read);

        using var doc = JsonDocument.Parse(response);
        return doc.RootElement.TryGetProperty("result", out var result) ? result : null;
    }
}
