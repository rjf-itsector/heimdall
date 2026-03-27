using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Vaults;

public class CreateVaultCommandHandler(
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IVaultServerKeyRepository serverKeyRepo,
    IUserRepository userRepo,
    IUserPublicKeyRepository userPublicKeyRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<VaultDto> Handle(CreateVaultCommand command, CancellationToken ct = default)
    {
        var creatorKeys = await userPublicKeyRepo.GetActiveByUserIdAsync(command.UserId, ct);
        if (creatorKeys.Count == 0)
            throw new ForbiddenException("User must have a registered public key to create a vault.");

        var vault = new Vault(command.OrganisationId, command.Name, command.UserId, command.Description);
        await vaultRepo.AddAsync(vault, ct);

        var ownerMember = new VaultMember(vault.Id, command.UserId, VaultRole.Owner, command.WrappedVekForCreator, command.UserId);
        await memberRepo.AddAsync(ownerMember, ct);

        var serverKey = new VaultServerKey(vault.Id, command.WrappedVekForServer);
        await serverKeyRepo.AddAsync(serverKey, ct);

        await vaultRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            command.OrganisationId,
            command.UserId,
            ActorType.User,
            AuditEventTypes.VaultCreated,
            string.Empty,
            vaultId: vault.Id,
            resourceId: vault.Id,
            resourceType: "Vault");
        await auditRepo.AppendAsync(auditEntry, ct);

        var creator = await userRepo.GetByIdAsync(command.UserId, ct);

        return new VaultDto(
            vault.Id,
            vault.OrganisationId,
            vault.Name,
            vault.Description,
            vault.CreatedAt,
            [new VaultMemberDto(ownerMember.UserId, creator?.DisplayName ?? "", creator?.Email ?? "", ownerMember.Role, ownerMember.AddedAt)]);
    }
}
