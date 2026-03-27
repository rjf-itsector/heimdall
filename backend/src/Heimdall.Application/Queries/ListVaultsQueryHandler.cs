using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;

namespace Heimdall.Application.Queries;

public class ListVaultsQueryHandler(IVaultRepository vaultRepo)
{
    public async Task<List<VaultDto>> Handle(ListVaultsQuery query, CancellationToken ct = default)
    {
        var vaults = await vaultRepo.GetByMemberUserIdAsync(query.UserId, ct);
        return vaults.Select(v => new VaultDto(
            v.Id,
            v.OrganisationId,
            v.Name,
            v.Description,
            v.CreatedAt,
            v.Members.Select(m => new VaultMemberDto(m.UserId, m.User?.DisplayName ?? "", m.User?.Email ?? "", m.Role, m.AddedAt)).ToList())).ToList();
    }
}
