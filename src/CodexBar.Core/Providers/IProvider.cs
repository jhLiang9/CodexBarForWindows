using CodexBar.Core.Models;

namespace CodexBar.Core.Providers;

public interface IProvider
{
    string ProviderId { get; }
    string DisplayName { get; }
    IReadOnlyList<MeterType> SupportedMeters { get; }
    IReadOnlyList<CredentialType> AcceptedCredentials { get; }
    Task<UsageResult> FetchAsync(CancellationToken ct = default);
}
