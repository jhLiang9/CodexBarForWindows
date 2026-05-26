using CodexBar.Core.Models;
using CodexBar.Core.Storage;

namespace CodexBar.Tests;

public class UsageStoreTests
{
    [Fact]
    public void Update_StoresResult()
    {
        var store = new UsageStore();
        var result = new UsageResult { ProviderId = "test", Status = ProviderStatus.Ok };

        store.Update(result);

        var stored = store.Get("test");
        Assert.NotNull(stored);
        Assert.Equal("test", stored.ProviderId);
        Assert.Equal(ProviderStatus.Ok, stored.Status);
    }

    [Fact]
    public void Update_RaisesProviderUpdated()
    {
        var store = new UsageStore();
        string? updatedId = null;
        store.ProviderUpdated += (id, _) => updatedId = id;

        store.Update(new UsageResult { ProviderId = "claude", Status = ProviderStatus.Ok });

        Assert.Equal("claude", updatedId);
    }

    [Fact]
    public void Update_OverwritesPrevious()
    {
        var store = new UsageStore();
        store.Update(new UsageResult { ProviderId = "test", Status = ProviderStatus.Ok });
        store.Update(new UsageResult { ProviderId = "test", Status = ProviderStatus.Error });

        var stored = store.Get("test");
        Assert.NotNull(stored);
        Assert.Equal(ProviderStatus.Error, stored.Status);
    }

    [Fact]
    public void Get_ReturnsNullForUnknown()
    {
        var store = new UsageStore();
        Assert.Null(store.Get("nonexistent"));
    }

    [Fact]
    public void Clear_RemovesAll()
    {
        var store = new UsageStore();
        store.Update(new UsageResult { ProviderId = "a", Status = ProviderStatus.Ok });
        store.Update(new UsageResult { ProviderId = "b", Status = ProviderStatus.Ok });

        store.Clear();

        Assert.Empty(store.GetAll());
    }
}
