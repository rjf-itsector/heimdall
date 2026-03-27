using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface ISecretRepository : IRepository<Secret>
{
    Task<List<Secret>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default);
    Task<Secret?> GetByNameAsync(Guid vaultId, string name, CancellationToken ct = default);
    Task<SecretVersion?> GetLatestVersionAsync(Guid secretId, CancellationToken ct = default);
    Task<List<SecretVersion>> GetVersionsAsync(Guid secretId, CancellationToken ct = default);
    Task<SecretVersion?> GetVersionByIdAsync(Guid secretId, Guid versionId, CancellationToken ct = default);
    Task<SecretVersion> AddVersionAsync(SecretVersion version, CancellationToken ct = default);
}
