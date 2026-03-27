using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class OrganisationRepository(HeimdallDbContext context)
    : RepositoryBase<Organisation>(context), IOrganisationRepository
{
}
