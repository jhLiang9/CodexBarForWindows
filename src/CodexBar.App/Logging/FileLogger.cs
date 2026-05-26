using System.IO;

namespace CodexBar.App.Logging;

public sealed class FileLogger
{
    private readonly string _logDir;
    private readonly object _lock = new();
    private const long MaxLogSize = 5 * 1024 * 1024; // 5 MB

    public FileLogger()
    {
        _logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CodexBar", "logs");
        Directory.CreateDirectory(_logDir);
    }

    public void Log(string message)
    {
        var line = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
        var logFile = Path.Combine(_logDir, $"codexbar-{DateTime.UtcNow:yyyyMMdd}.log");

        lock (_lock)
        {
            RotateIfNeeded(logFile);
            File.AppendAllText(logFile, line);
        }
    }

    public void LogError(Exception ex, string context = "")
    {
        Log($"ERROR {context}: {ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}");
    }

    private void RotateIfNeeded(string logFile)
    {
        if (!File.Exists(logFile)) return;
        var info = new FileInfo(logFile);
        if (info.Length > MaxLogSize)
        {
            var backup = Path.Combine(_logDir, $"codexbar-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N[..8]}.log");
            File.Move(logFile, backup);
        }
    }
}
