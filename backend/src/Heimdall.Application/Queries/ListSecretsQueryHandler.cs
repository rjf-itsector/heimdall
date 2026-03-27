using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class ListSecretsQueryHandler(
    ISecretRepository secretRepo,
    IVaultMemberRepository memberRepo)
{
    public async Task<List<SecretSummaryDto>> Handle(ListSecretsQuery query, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        var secrets = await secretRepo.GetByVaultIdAsync(query.VaultId, ct);

        return secrets
            .Where(s => !s.IsDeleted)
            .Select(s => new SecretSummaryDto(s.Id, s.VaultId, s.Name, s.Type, s.CreatedAt))
            .ToList();
    }
}
