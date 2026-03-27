using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IOrganisationRepository : IRepository<Organisation>
{
    Task<Organisation?> GetFirstAsync(CancellationToken ct = default);
}
