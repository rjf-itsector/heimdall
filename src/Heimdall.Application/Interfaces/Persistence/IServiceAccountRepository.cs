using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IServiceAccountRepository : IRepository<ServiceAccount>
{
    Task<List<ServiceAccount>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default);
    Task<ServiceAccount?> GetByHashedSecretAsync(string hashedSecret, CancellationToken ct = default);
}
