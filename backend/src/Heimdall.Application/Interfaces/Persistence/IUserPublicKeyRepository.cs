using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IUserPublicKeyRepository : IRepository<UserPublicKey>
{
    Task<List<UserPublicKey>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<UserPublicKey?> GetByIdAndUserIdAsync(Guid keyId, Guid userId, CancellationToken ct = default);
}
