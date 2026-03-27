using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetSecretQueryHandler(
    ISecretRepository secretRepo,
    IVaultMemberRepository memberRepo)
{
    public async Task<SecretDto> Handle(GetSecretQuery query, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        var secret = await secretRepo.GetByIdAsync(query.SecretId, ct)
            ?? throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.IsDeleted)
            throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.VaultId != query.VaultId)
            throw new NotFoundException($"Secret {query.SecretId} not found in vault {query.VaultId}.");

        var latestVersion = await secretRepo.GetLatestVersionAsync(query.SecretId, ct);

        return new SecretDto(
            secret.Id, secret.VaultId, secret.Name, secret.Type, secret.CreatedAt,
            latestVersion?.CiphertextBase64,
            latestVersion?.IvBase64,
            latestVersion?.TagBase64);
    }
}
