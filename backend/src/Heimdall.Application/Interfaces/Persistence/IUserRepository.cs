using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByOidcSubjectAsync(string subject, CancellationToken ct = default);
    Task<User?> GetByOidcSubjectAsync(Guid orgId, string subject, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(Guid orgId, string email, CancellationToken ct = default);
    Task<List<User>> GetByOrganisationIdAsync(Guid orgId, CancellationToken ct = default);
    Task<(List<User> Items, int Total)> ListByOrganisationIdAsync(
        Guid orgId, bool? isActive, int skip, int take, CancellationToken ct = default);
    Task<List<User>> SearchByNameAsync(Guid orgId, string query, int take = 10, CancellationToken ct = default);
}
