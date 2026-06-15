using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CommandLine;

namespace CodexBar.CLI;

class Program
{
    static async Task<int> Main(string[] args)
    {
        return await Parser.Default.ParseArguments<UsageOptions, CostOptions, ConfigOptions, ServeOptions>(args)
            .MapResult(
                (UsageOptions opts) => RunUsageAsync(opts),
                (CostOptions opts) => RunCostAsync(opts),
                (ConfigOptions opts) => RunConfigAsync(opts),
                (ServeOptions opts) => RunServeAsync(opts),
                errs => Task.FromResult(1));
    }

    static async Task<int> RunUsageAsync(UsageOptions opts)
    {
        var registry = new CodexBar.Core.Providers.ProviderRegistry();
        registry.DiscoverAndRegister(typeof(CodexBar.Providers.Claude.ClaudeProvider).Assembly);

        var store = new CodexBar.Core.Storage.UsageStore();
        var scheduler = new CodexBar.Core.Providers.RefreshScheduler(registry, store);

        // Enable requested providers
        var providers = opts.Provider.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? registry.All.ToList()
            : registry.All.Where(p => p.ProviderId.Equals(opts.Provider, StringComparison.OrdinalIgnoreCase)).ToList();

        if (providers.Count == 0)
        {
            Console.WriteLine($"Provider '{opts.Provider}' not found. Available: {string.Join(", ", registry.AllIds)}");
            return 1;
        }

        foreach (var p in providers)
            scheduler.EnableProvider(p.ProviderId);

        await scheduler.RefreshOnceAsync();

        var results = store.GetAll();

        if (opts.Json)
        {
            Console.WriteLine(JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        // Table output
        Console.WriteLine($"{"Provider",-12} {"Session",-12} {"Weekly",-12} {"Status",-10} {"Source"}");
        Console.WriteLine(new string('-', 60));
        foreach (var kv in results)
        {
            var r = kv.Value;
            var session = r.Meters.FirstOrDefault(m => m.Type == CodexBar.Core.Models.MeterType.Session);
            var weekly = r.Meters.FirstOrDefault(m => m.Type == CodexBar.Core.Models.MeterType.Weekly);
            Console.WriteLine($"{r.ProviderId,-12} {FormatMeter(session),-12} {FormatMeter(weekly),-12} {r.Status,-10} {r.SourceLabel ?? ""}");
        }

        return 0;
    }

    static async Task<int> RunCostAsync(CostOptions opts)
    {
        var provider = opts.Provider.ToLowerInvariant();

        if (opts.Json)
        {
            var jsonResults = new Dictionary<string, object>();
            if (provider is "claude" or "all")
            {
                var claudeSummary = await CodexBar.Providers.Claude.ClaudeCostScanner.ScanLast30DaysAsync();
                jsonResults["claude"] = claudeSummary;
            }
            if (provider is "codex" or "all")
            {
                var codexSummary = await CodexBar.Providers.Codex.CodexCostScanner.ScanAsync();
                jsonResults["codex"] = codexSummary;
            }
            Console.WriteLine(JsonSerializer.Serialize(jsonResults, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        if (provider is "claude" or "all")
        {
            var summary = await CodexBar.Providers.Claude.ClaudeCostScanner.ScanLast30DaysAsync();
            Console.WriteLine("Claude — Last 30 days:");
            Console.WriteLine($"  Cost:          ${summary.TotalCost:F4}");
            Console.WriteLine($"  Input tokens:  {summary.InputTokens:N0}");
            Console.WriteLine($"  Output tokens: {summary.OutputTokens:N0}");
        }

        if (provider is "codex" or "all")
        {
            var summary = await CodexBar.Providers.Codex.CodexCostScanner.ScanAsync();
            Console.WriteLine("Codex — Last 30 days:");
            Console.WriteLine($"  Cost:          ${summary.TotalCost:F4}");
            Console.WriteLine($"  Input tokens:  {summary.InputTokens:N0}");
            Console.WriteLine($"  Output tokens: {summary.OutputTokens:N0}");
        }

        return 0;
    }

    static Task<int> RunConfigAsync(ConfigOptions opts)
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var settingsPath = Path.Combine(appData, "CodexBar", "settings.json");

        if (opts.Value != null)
        {
            // Set value
            Dictionary<string, object>? settings = [];
            if (File.Exists(settingsPath))
            {
                var json = File.ReadAllText(settingsPath);
                settings = JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? [];
            }
            settings[opts.Key] = opts.Value;
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{opts.Key} set to {opts.Value}");
            return Task.FromResult(0);
        }

        // Read value
        if (!File.Exists(settingsPath))
        {
            Console.WriteLine("No settings file found.");
            return Task.FromResult(1);
        }

        var allSettings = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(settingsPath));
        if (allSettings?.TryGetValue(opts.Key, out var val) == true)
        {
            Console.WriteLine(val.ValueKind == JsonValueKind.String ? val.GetString() : val.GetRawText());
        }
        else
        {
            Console.WriteLine($"Key '{opts.Key}' not found.");
        }

        return Task.FromResult(0);
    }

    static async Task<int> RunServeAsync(ServeOptions opts)
    {
        var port = opts.Port;
        var registry = new CodexBar.Core.Providers.ProviderRegistry();
        registry.DiscoverAndRegister(typeof(CodexBar.Providers.Claude.ClaudeProvider).Assembly);

        var store = new CodexBar.Core.Storage.UsageStore();
        var scheduler = new CodexBar.Core.Providers.RefreshScheduler(registry, store);

        foreach (var p in registry.All)
            scheduler.EnableProvider(p.ProviderId);

        var cts = new CancellationTokenSource();
        scheduler.Interval = TimeSpan.FromMinutes(2);
        scheduler.Start();

        var prefix = $"http://localhost:{port}/";
        using var listener = new System.Net.HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        var apiKeyBytes = new byte[32];
        RandomNumberGenerator.Fill(apiKeyBytes);
        var apiKey = Convert.ToBase64String(apiKeyBytes);
        CryptographicOperations.ZeroMemory(apiKeyBytes);

        Console.WriteLine($"CodexBar serve listening on {prefix}");
        Console.WriteLine($"API Key: {apiKey}");
        Console.WriteLine("Press Ctrl+C to stop.");

        var serializerOpts = new JsonSerializerOptions { WriteIndented = true };

        while (!cts.Token.IsCancellationRequested)
        {
            var context = await listener.GetContextAsync();
            var response = context.Response;

            try
            {
                // Block browser cross-origin requests
                if (context.Request.Headers["Origin"] != null)
                {
                    await WriteJsonResponse(response, 403, new { error = "Forbidden" });
                    continue;
                }

                // Validate API key using a constant-time comparison to avoid a timing oracle
                // on the loopback listener (plain != short-circuits on the first differing byte).
                var authHeader = context.Request.Headers["Authorization"];
                var authorized = false;
                if (authHeader != null && authHeader.StartsWith("Bearer ", StringComparison.Ordinal))
                {
                    var expected = Encoding.UTF8.GetBytes(apiKey);
                    var provided = Encoding.UTF8.GetBytes(authHeader["Bearer ".Length..]);
                    authorized = provided.Length == expected.Length
                        && CryptographicOperations.FixedTimeEquals(provided, expected);
                }
                if (!authorized)
                {
                    await WriteJsonResponse(response, 401, new { error = "Unauthorized" });
                    continue;
                }

                var results = store.GetAll();
                await WriteJsonResponse(response, 200, results);
            }
            catch
            {
                await WriteJsonResponse(response, 500, new { error = "Internal server error" });
            }
            finally
            {
                response.Close();
            }
        }

        scheduler.Dispose();
        return 0;
    }

    static string FormatMeter(CodexBar.Core.Models.MeterValue? meter)
    {
        if (meter == null) return "—";
        return $"{meter.Percentage:F0}% ({meter.ResetLabel})";
    }

    static async Task WriteJsonResponse(HttpListenerResponse response, int statusCode, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var buffer = System.Text.Encoding.UTF8.GetBytes(json);
        response.StatusCode = statusCode;
        response.ContentType = "application/json";
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
    }
}

[Verb("usage", HelpText = "Show current usage for providers")]
class UsageOptions
{
    [Option('p', "provider", Default = "all", HelpText = "Provider name or 'all'")]
    public string Provider { get; set; } = "all";

    [Option("json", Default = false, HelpText = "Output as JSON")]
    public bool Json { get; set; }
}

[Verb("cost", HelpText = "Show local cost from JSONL logs")]
class CostOptions
{
    [Option('p', "provider", Default = "all", HelpText = "Provider name or 'all'")]
    public string Provider { get; set; } = "all";

    [Option("json", Default = false, HelpText = "Output as JSON")]
    public bool Json { get; set; }
}

[Verb("config", HelpText = "Read or write configuration")]
class ConfigOptions
{
    [Value(0, Required = true, HelpText = "Configuration key")]
    public string Key { get; set; } = "";

    [Value(1, Required = false, HelpText = "Value to set (omit to read)")]
    public string? Value { get; set; }
}

[Verb("serve", HelpText = "Start local HTTP API server")]
class ServeOptions
{
    [Option("port", Default = 37271, HelpText = "Port to listen on")]
    public int Port { get; set; } = 37271;
}
