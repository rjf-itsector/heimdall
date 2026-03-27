using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class VaultRepository(HeimdallDbContext context) : RepositoryBase<Vault>(context), IVaultRepository
{
    public Task<List<Vault>> GetByOrganisationIdAsync(Guid orgId, CancellationToken ct = default)
        => Context.Vaults
            .Where(v => v.OrganisationId == orgId)
            .ToListAsync(ct);

    public Task<Vault?> GetByIdWithMembersAsync(Guid id, CancellationToken ct = default)
        => Context.Vaults
            .Include(v => v.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<bool> ExistsByNameAsync(Guid orgId, string name, CancellationToken ct = default)
        => Context.Vaults
            .AnyAsync(v => v.OrganisationId == orgId && v.Name == name, ct);

    public Task<List<Vault>> GetByMemberUserIdAsync(Guid userId, CancellationToken ct = default)
        => Context.Vaults
            .Include(v => v.Members)
                .ThenInclude(m => m.User)
            .Where(v => v.DeletedAt == null && v.Members.Any(m => m.UserId == userId))
            .ToListAsync(ct);
}
