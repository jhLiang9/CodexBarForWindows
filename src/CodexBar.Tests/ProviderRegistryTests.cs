using CodexBar.Core.Models;
using CodexBar.Core.Providers;

namespace CodexBar.Tests;

public class ProviderRegistryTests
{
    [Fact]
    public void Register_AddsProvider()
    {
        var registry = new ProviderRegistry();
        registry.Register(new TestProvider("p1", "Provider 1"));

        Assert.Single(registry.All);
        Assert.Equal("p1", registry.All[0].ProviderId);
    }

    [Fact]
    public void Get_ReturnsRegisteredProvider()
    {
        var registry = new ProviderRegistry();
        registry.Register(new TestProvider("claude", "Claude"));

        var provider = registry.Get("claude");
        Assert.NotNull(provider);
        Assert.Equal("Claude", provider.DisplayName);
    }

    [Fact]
    public void Get_ReturnsNullForUnknown()
    {
        var registry = new ProviderRegistry();
        Assert.Null(registry.Get("unknown"));
    }

    [Fact]
    public void DiscoverAndRegister_FindsProviders()
    {
        var registry = new ProviderRegistry();
        registry.DiscoverAndRegister(typeof(CodexBar.Providers.Claude.ClaudeProvider).Assembly);

        Assert.NotEmpty(registry.All);
        Assert.Contains(registry.All, p => p.ProviderId == "claude");
        Assert.Contains(registry.All, p => p.ProviderId == "codex");
    }
}

file sealed class TestProvider(string id, string name) : IProvider
{
    public string ProviderId => id;
    public string DisplayName => name;
    public IReadOnlyList<MeterType> SupportedMeters => [MeterType.Session];
    public IReadOnlyList<CredentialType> AcceptedCredentials => [CredentialType.ApiKey];
    public Task<UsageResult> FetchAsync(CancellationToken ct = default) =>
        Task.FromResult(new UsageResult { ProviderId = ProviderId, Status = ProviderStatus.Ok });
}
