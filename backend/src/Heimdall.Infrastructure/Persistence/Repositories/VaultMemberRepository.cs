using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class VaultMemberRepository(HeimdallDbContext context) : RepositoryBase<VaultMember>(context), IVaultMemberRepository
{
    public Task<VaultMember?> GetByVaultAndUserAsync(Guid vaultId, Guid userId, CancellationToken ct = default)
        => Context.VaultMembers
            .FirstOrDefaultAsync(m => m.VaultId == vaultId && m.UserId == userId, ct);

    public Task<List<VaultMember>> GetByVaultIdAsync(Guid vaultId, CancellationToken ct = default)
        => Context.VaultMembers
            .Where(m => m.VaultId == vaultId)
            .ToListAsync(ct);

    public Task<List<VaultMember>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => Context.VaultMembers
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);

    public Task RemoveAsync(VaultMember member, CancellationToken ct = default)
    {
        Context.VaultMembers.Remove(member);
        return Task.CompletedTask;
    }
}
