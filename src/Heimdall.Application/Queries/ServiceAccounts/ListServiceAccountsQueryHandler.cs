using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries.ServiceAccounts;

public class ListServiceAccountsQueryHandler(
    IVaultMemberRepository memberRepo,
    IServiceAccountRepository serviceAccountRepo)
{
    public async Task<List<ServiceAccountDto>> Handle(
        ListServiceAccountsQuery query,
        CancellationToken ct = default)
    {
        _ = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.RequestingUserId, ct)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        var accounts = await serviceAccountRepo.GetByVaultIdAsync(query.VaultId, ct);

        return accounts
            .Select(sa => new ServiceAccountDto(
                sa.Id, sa.VaultId, sa.Name, sa.Description, sa.Type, sa.IsActive, sa.CreatedAt))
            .ToList();
    }
}
