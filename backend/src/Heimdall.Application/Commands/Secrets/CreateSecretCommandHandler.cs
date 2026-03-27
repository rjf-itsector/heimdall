using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Secrets;

public class CreateSecretCommandHandler(
    ISecretRepository secretRepo,
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<SecretDto> Handle(CreateSecretCommand command, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdAsync(command.VaultId, ct)
            ?? throw new NotFoundException($"Vault {command.VaultId} not found.");

        var member = await memberRepo.GetByVaultAndUserAsync(command.VaultId, command.UserId, ct)
            ?? throw new ForbiddenException("User is not a member of this vault.");

        if (member.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot create secrets.");

        var existing = await secretRepo.GetByNameAsync(command.VaultId, command.Name, ct);
        if (existing is not null)
            throw new ConflictException($"A secret named '{command.Name}' already exists in this vault.");

        var secret = new Secret(command.VaultId, command.Name, command.Type, command.UserId);
        await secretRepo.AddAsync(secret, ct);

        var version = new SecretVersion(
            secret.Id, 1,
            command.CiphertextBase64, command.IvBase64, command.TagBase64,
            command.UserId, command.MetadataJson);
        await secretRepo.AddVersionAsync(version, ct);

        await secretRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            vault.OrganisationId,
            command.UserId,
            ActorType.User,
            AuditEventTypes.SecretCreated,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: secret.Id,
            resourceType: "Secret");
        await auditRepo.AppendAsync(auditEntry, ct);

        return new SecretDto(
            secret.Id, secret.VaultId, secret.Name, secret.Type, secret.CreatedAt,
            command.CiphertextBase64, command.IvBase64, command.TagBase64);
    }
}
