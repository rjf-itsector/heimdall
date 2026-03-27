using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries.Admin;

public record AdminVaultDto(
    Guid Id,
    Guid OrganisationId,
    string Name,
    string? Description,
    DateTime CreatedAt,
    DateTime? DeletedAt);

public class AdminListVaultsQueryHandler(
    IVaultRepository vaultRepo,
    IUserRepository userRepo)
{
    public async Task<List<AdminVaultDto>> Handle(AdminListVaultsQuery query, CancellationToken ct = default)
    {
        var admin = await userRepo.GetByIdAsync(query.RequestingUserId, ct)
            ?? throw new NotFoundException("Requesting user not found.");

        if (!admin.IsOrgAdmin)
            throw new ForbiddenException("Only org admins can list all vaults.");

        var vaults = await vaultRepo.GetByOrganisationIdAsync(query.OrganisationId, ct);

        return vaults.Select(v =>
            new AdminVaultDto(v.Id, v.OrganisationId, v.Name, v.Description, v.CreatedAt, v.DeletedAt))
            .ToList();
    }
}
