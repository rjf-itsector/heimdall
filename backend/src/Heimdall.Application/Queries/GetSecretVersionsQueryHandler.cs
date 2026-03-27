using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetSecretVersionsQueryHandler(
    ISecretRepository secretRepo,
    IVaultMemberRepository memberRepo)
{
    public async Task<List<SecretVersionDto>> Handle(GetSecretVersionsQuery query, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        var secret = await secretRepo.GetByIdAsync(query.SecretId, ct)
            ?? throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.IsDeleted)
            throw new NotFoundException($"Secret {query.SecretId} not found.");

        if (secret.VaultId != query.VaultId)
            throw new NotFoundException($"Secret {query.SecretId} not found in vault {query.VaultId}.");

        var versions = await secretRepo.GetVersionsAsync(query.SecretId, ct);

        return versions
            .Select(v => new SecretVersionDto(v.Id, v.VersionNumber, v.CiphertextBase64, v.IvBase64, v.TagBase64, v.MetadataJson, v.CreatedAt))
            .ToList();
    }
}
