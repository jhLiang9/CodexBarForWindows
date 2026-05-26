using CodexBar.Core.Models;

namespace CodexBar.Core.Storage;

public sealed class UsageStore
{
    private readonly Dictionary<string, UsageResult> _results = new();
    private readonly object _lock = new();

    public event Action<string, UsageResult>? ProviderUpdated;
    public event Action? StoreRefreshed;

    public void Update(UsageResult result)
    {
        lock (_lock)
        {
            _results[result.ProviderId] = result;
        }
        ProviderUpdated?.Invoke(result.ProviderId, result);
    }

    public void UpdateMany(IEnumerable<UsageResult> results)
    {
        foreach (var r in results) Update(r);
        StoreRefreshed?.Invoke();
    }

    public UsageResult? Get(string providerId)
    {
        lock (_lock)
        {
            return _results.GetValueOrDefault(providerId);
        }
    }

    public IReadOnlyDictionary<string, UsageResult> GetAll()
    {
        lock (_lock)
        {
            return new Dictionary<string, UsageResult>(_results);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _results.Clear();
        }
    }
}
