using CodexBar.Core.Models;
using CodexBar.Core.Storage;
using System.Collections.Concurrent;

namespace CodexBar.Core.Providers;

public sealed class RefreshScheduler : IDisposable
{
    private readonly ProviderRegistry _registry;
    private readonly UsageStore _store;
    private readonly HashSet<string> _enabledProviders = new();
    private readonly ConcurrentDictionary<string, bool> _isRunning = new();
    private CancellationTokenSource? _cts;
    private TimeSpan _interval = TimeSpan.FromMinutes(5);
    private Task? _loopTask;

    public RefreshScheduler(ProviderRegistry registry, UsageStore store)
    {
        _registry = registry;
        _store = store;
    }

    public TimeSpan Interval
    {
        get => _interval;
        set
        {
            _interval = value;
            if (_loopTask != null) Restart();
        }
    }

    public void EnableProvider(string providerId) => _enabledProviders.Add(providerId);
    public void DisableProvider(string providerId) => _enabledProviders.Remove(providerId);

    public void Start()
    {
        if (_loopTask != null) return;
        _cts = new CancellationTokenSource();
        _loopTask = RunLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _loopTask = null;
    }

    public async Task RefreshOnceAsync(CancellationToken ct = default)
    {
        var providers = _registry.All.Where(p => _enabledProviders.Contains(p.ProviderId)).ToList();
        var tasks = providers.Select(p => FetchWithLockAsync(p, ct));
        var results = await Task.WhenAll(tasks);
        _store.UpdateMany(results.Where(r => r != null)!);
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await RefreshOnceAsync(ct).ConfigureAwait(false);

            if (_interval == TimeSpan.Zero) break;
            try
            {
                await Task.Delay(_interval, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task<UsageResult?> FetchWithLockAsync(IProvider provider, CancellationToken ct)
    {
        if (!_isRunning.TryAdd(provider.ProviderId, true)) return null;
        try
        {
            return await provider.FetchAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { return null; }
        catch (Exception ex)
        {
            return new UsageResult
            {
                ProviderId = provider.ProviderId,
                Status = ProviderStatus.Error,
                ErrorMessage = ex.Message
            };
        }
        finally
        {
            _isRunning.TryRemove(provider.ProviderId, out _);
        }
    }

    private void Restart()
    {
        Stop();
        Start();
    }

    public void Dispose()
    {
        Stop();
    }
}
