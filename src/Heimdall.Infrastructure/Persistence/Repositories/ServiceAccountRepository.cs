using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class ServiceAccountRepository(HeimdallDbContext context)
    : RepositoryBase<ServiceAccount>(context), IServiceAccountRepository
{
    public Task<List<ServiceAccount>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default)
        => Context.ServiceAccounts
            .Where(sa => sa.VaultId == vaultId)
            .ToListAsync(ct);

    public Task<ServiceAccount?> GetByHashedSecretAsync(string hashedSecret, CancellationToken ct = default)
        => Context.ServiceAccounts
            .FirstOrDefaultAsync(sa => sa.HashedSecret == hashedSecret && sa.IsActive, ct);
}
