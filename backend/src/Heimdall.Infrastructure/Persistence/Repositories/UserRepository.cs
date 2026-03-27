using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class UserRepository(HeimdallDbContext context) : RepositoryBase<User>(context), IUserRepository
{
    public Task<User?> GetByOidcSubjectAsync(string subject, CancellationToken ct = default)
        => Context.Users
            .FirstOrDefaultAsync(u => u.OidcSubject == subject, ct);

    public Task<User?> GetByOidcSubjectAsync(Guid orgId, string subject, CancellationToken ct = default)
        => Context.Users
            .FirstOrDefaultAsync(u => u.OrganisationId == orgId && u.OidcSubject == subject, ct);

    public Task<User?> GetByEmailAsync(Guid orgId, string email, CancellationToken ct = default)
        => Context.Users
            .FirstOrDefaultAsync(u => u.OrganisationId == orgId && u.Email == email, ct);

    public Task<List<User>> GetByOrganisationIdAsync(Guid orgId, CancellationToken ct = default)
        => Context.Users
            .Where(u => u.OrganisationId == orgId)
            .ToListAsync(ct);

    public async Task<(List<User> Items, int Total)> ListByOrganisationIdAsync(
        Guid orgId, bool? isActive, int skip, int take, CancellationToken ct = default)
    {
        var query = Context.Users.Where(u => u.OrganisationId == orgId);
        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.Email).Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public Task<List<User>> SearchByNameAsync(Guid orgId, string query, int take = 10, CancellationToken ct = default)
        => Context.Users
            .Where(u => u.OrganisationId == orgId && u.IsActive &&
                        (u.DisplayName.ToLower().Contains(query.ToLower()) || u.Email.ToLower().Contains(query.ToLower())))
            .OrderBy(u => u.DisplayName)
            .Take(take)
            .ToListAsync(ct);
}
