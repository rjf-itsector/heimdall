using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Admin;

public class AdminDeleteVaultCommandHandler(
    IVaultRepository vaultRepo,
    IUserRepository userRepo,
    IAuditLogRepository auditRepo)
{
    public async Task Handle(AdminDeleteVaultCommand command, CancellationToken ct = default)
    {
        var admin = await userRepo.GetByIdAsync(command.RequestingUserId, ct)
            ?? throw new NotFoundException("Requesting user not found.");

        if (!admin.IsOrgAdmin)
            throw new ForbiddenException("Only org admins can perform admin vault deletion.");

        var vault = await vaultRepo.GetByIdAsync(command.VaultId, ct)
            ?? throw new NotFoundException("Vault not found.");

        if (vault.OrganisationId != command.OrganisationId)
            throw new ForbiddenException("Vault does not belong to your organisation.");

        vault.SoftDelete();
        await vaultRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            command.OrganisationId,
            command.RequestingUserId,
            ActorType.User,
            AuditEventTypes.VaultDeleted,
            string.Empty,
            vaultId: vault.Id,
            resourceId: vault.Id,
            resourceType: "Vault");
        await auditRepo.AppendAsync(auditEntry, ct);
    }
}
