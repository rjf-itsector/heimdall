using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IVaultRepository : IRepository<Vault>
{
    Task<List<Vault>> GetByOrganisationIdAsync(Guid orgId, CancellationToken ct = default);
    Task<Vault?> GetByIdWithMembersAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(Guid orgId, string name, CancellationToken ct = default);
    Task<List<Vault>> GetByMemberUserIdAsync(Guid userId, CancellationToken ct = default);
}
