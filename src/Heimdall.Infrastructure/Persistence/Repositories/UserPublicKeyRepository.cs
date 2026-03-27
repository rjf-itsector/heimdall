using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class UserPublicKeyRepository(HeimdallDbContext context)
    : RepositoryBase<UserPublicKey>(context), IUserPublicKeyRepository
{
    public Task<List<UserPublicKey>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default)
        => Context.UserPublicKeys
            .Where(k => k.UserId == userId && k.IsActive)
            .ToListAsync(ct);

    public Task<UserPublicKey?> GetByIdAndUserIdAsync(Guid keyId, Guid userId, CancellationToken ct = default)
        => Context.UserPublicKeys
            .FirstOrDefaultAsync(k => k.Id == keyId && k.UserId == userId, ct);
}
