using System.Reflection;
using CodexBar.Core.Models;

namespace CodexBar.Core.Providers;

public sealed class ProviderRegistry
{
    private readonly Dictionary<string, IProvider> _providers = new();

    public void Register(IProvider provider) => _providers[provider.ProviderId] = provider;

    public void DiscoverAndRegister(params Assembly[] assemblies)
    {
        var providerType = typeof(IProvider);
        foreach (var asm in assemblies)
        {
            foreach (var type in asm.GetTypes())
            {
                if (!type.IsAbstract && !type.IsGenericTypeDefinition && providerType.IsAssignableFrom(type))
                {
                    try
                    {
                        var provider = (IProvider)Activator.CreateInstance(type)!;
                        Register(provider);
                    }
                    catch (MissingMethodException)
                    {
                        // Skip providers without parameterless constructors
                    }
                }
            }
        }
    }

    public IProvider? Get(string providerId) => _providers.GetValueOrDefault(providerId);
    public IReadOnlyList<IProvider> All => _providers.Values.ToList().AsReadOnly();
    public IReadOnlyList<string> AllIds => _providers.Keys.ToList().AsReadOnly();
}
