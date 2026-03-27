using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IVaultMemberRepository : IRepository<VaultMember>
{
    Task<VaultMember?> GetByVaultAndUserAsync(Guid vaultId, Guid userId, CancellationToken ct = default);
    Task<List<VaultMember>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default);
    Task<List<VaultMember>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task RemoveAsync(VaultMember member, CancellationToken ct = default);
}
