using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class SecretRepository(HeimdallDbContext context) : RepositoryBase<Secret>(context), ISecretRepository
{
    public Task<List<Secret>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default)
        => Context.Secrets
            .Where(s => s.VaultId == vaultId)
            .ToListAsync(ct);

    public Task<Secret?> GetByNameAsync(Guid vaultId, string name, CancellationToken ct = default)
        => Context.Secrets
            .FirstOrDefaultAsync(s => s.VaultId == vaultId && s.Name == name, ct);

    public Task<SecretVersion?> GetLatestVersionAsync(Guid secretId, CancellationToken ct = default)
        => Context.SecretVersions
            .Where(sv => sv.SecretId == secretId)
            .OrderByDescending(sv => sv.VersionNumber)
            .FirstOrDefaultAsync(ct);

    public Task<List<SecretVersion>> GetVersionsAsync(Guid secretId, CancellationToken ct = default)
        => Context.SecretVersions
            .Where(sv => sv.SecretId == secretId)
            .OrderByDescending(sv => sv.VersionNumber)
            .ToListAsync(ct);

    public Task<SecretVersion?> GetVersionByIdAsync(Guid secretId, Guid versionId, CancellationToken ct = default)
        => Context.SecretVersions
            .FirstOrDefaultAsync(sv => sv.SecretId == secretId && sv.Id == versionId, ct);

    public async Task<SecretVersion> AddVersionAsync(SecretVersion version, CancellationToken ct = default)
    {
        await Context.SecretVersions.AddAsync(version, ct);
        return version;
    }
}
