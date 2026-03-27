using Heimdall.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public abstract class RepositoryBase<T>(HeimdallDbContext context) : IRepository<T> where T : class
{
    protected readonly HeimdallDbContext Context = context;

    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await Context.Set<T>().FindAsync([id], ct);

    public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await Context.Set<T>().AddAsync(entity, ct);
        return entity;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
        => Context.SaveChangesAsync(ct);
}
