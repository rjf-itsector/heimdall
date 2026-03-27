using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class OrganisationRepository(HeimdallDbContext context)
    : RepositoryBase<Organisation>(context), IOrganisationRepository
{
    public Task<Organisation?> GetFirstAsync(CancellationToken ct = default)
        => Context.Organisations.FirstOrDefaultAsync(ct);
}
