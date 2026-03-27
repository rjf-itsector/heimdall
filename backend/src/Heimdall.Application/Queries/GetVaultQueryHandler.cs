using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetVaultQueryHandler(IVaultRepository vaultRepo)
{
    public async Task<VaultDto> Handle(GetVaultQuery query, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(query.VaultId, ct)
            ?? throw new NotFoundException($"Vault {query.VaultId} not found.");

        if (!vault.Members.Any(m => m.UserId == query.RequestingUserId))
            throw new ForbiddenException("Access denied.");

        return new VaultDto(
            vault.Id,
            vault.OrganisationId,
            vault.Name,
            vault.Description,
            vault.CreatedAt,
            vault.Members.Select(m => new VaultMemberDto(m.UserId, m.User?.DisplayName ?? "", m.User?.Email ?? "", m.Role, m.AddedAt)).ToList());
    }
}
