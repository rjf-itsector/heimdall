using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetSecretVersionQueryHandler(
    ISecretRepository secretRepo,
    IVaultMemberRepository memberRepo)
{
    public async Task<SecretVersionDto> Handle(GetSecretVersionQuery query, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        var secret = await secretRepo.GetByIdAsync(query.SecretId, ct)
            ?? throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.IsDeleted)
            throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.VaultId != query.VaultId)
            throw new NotFoundException($"Secret {query.SecretId} not found in vault {query.VaultId}.");

        var version = await secretRepo.GetVersionByIdAsync(query.SecretId, query.VersionId, ct)
            ?? throw new NotFoundException($"Version {query.VersionId} not found for secret {query.SecretId}.");

        return new SecretVersionDto(
            version.Id, version.VersionNumber, version.CiphertextBase64,
            version.IvBase64, version.TagBase64, version.MetadataJson, version.CreatedAt);
    }
}
