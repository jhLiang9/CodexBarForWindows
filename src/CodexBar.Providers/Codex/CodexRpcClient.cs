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

        // Codex app-server 以换行分帧。单次 ReadAsync 只能拿到 TCP 当前可读字节，
        // 可能只是部分帧（尤其响应接近或超过一个 MTU 时），导致 JsonDocument.Parse 抛异常、
        // provider 静默回退到慢速 CLI 路径。按行读取直到取得完整一帧。
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var response = await reader.ReadLineAsync(ct);
        if (string.IsNullOrEmpty(response))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(response);
        // Clone() 避免 JsonElement 在 using JsonDocument 释放后被访问（ObjectDisposedException）。
        return doc.RootElement.TryGetProperty("result", out var result) ? result.Clone() : null;
    }
}
