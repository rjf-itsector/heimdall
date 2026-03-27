using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Secrets;

public class UpdateSecretCommandHandler(
    ISecretRepository secretRepo,
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<SecretDto> Handle(UpdateSecretCommand command, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(command.VaultId, command.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        if (member.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot update secrets.");

        var secret = await secretRepo.GetByIdAsync(command.SecretId, ct)
            ?? throw new NotFoundException($"Secret {command.SecretId} not found.");

        if (secret.VaultId != command.VaultId)
            throw new NotFoundException($"Secret {command.SecretId} not found in vault {command.VaultId}.");

        var latestVersion = await secretRepo.GetLatestVersionAsync(command.SecretId, ct);
        var nextVersionNumber = (latestVersion?.VersionNumber ?? 0) + 1;

        var version = new SecretVersion(
            command.SecretId, nextVersionNumber,
            command.CiphertextBase64, command.IvBase64, command.TagBase64,
            command.UserId, command.MetadataJson);
        await secretRepo.AddVersionAsync(version, ct);

        await secretRepo.SaveChangesAsync(ct);

        var vault = await vaultRepo.GetByIdAsync(command.VaultId, ct);
        if (vault is not null)
        {
            var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
            var auditEntry = new AuditLogEntry(
                seqNo + 1,
                vault.OrganisationId,
                command.UserId,
                ActorType.User,
                AuditEventTypes.SecretUpdated,
                string.Empty,
                vaultId: command.VaultId,
                resourceId: command.SecretId,
                resourceType: "Secret");
            await auditRepo.AppendAsync(auditEntry, ct);
        }

        return new SecretDto(
            secret.Id, secret.VaultId, secret.Name, secret.Type, secret.CreatedAt,
            command.CiphertextBase64, command.IvBase64, command.TagBase64);
    }
}
