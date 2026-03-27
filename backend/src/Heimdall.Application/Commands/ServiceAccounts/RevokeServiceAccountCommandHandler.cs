using Heimdall.Application.Constants;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.ServiceAccounts;

public class RevokeServiceAccountCommandHandler(
    IVaultMemberRepository memberRepo,
    IServiceAccountRepository serviceAccountRepo,
    IAuditLogRepository auditRepo)
{
    public async Task Handle(RevokeServiceAccountCommand command, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(command.VaultId, command.RequestingUserId, ct)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        if (member.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot revoke service accounts.");

        var sa = await serviceAccountRepo.GetByIdAsync(command.ServiceAccountId, ct)
            ?? throw new NotFoundException($"Service account {command.ServiceAccountId} not found.");

        if (sa.VaultId != command.VaultId)
            throw new NotFoundException($"Service account {command.ServiceAccountId} not found in vault {command.VaultId}.");

        sa.Deactivate();
        await serviceAccountRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            command.OrganisationId,
            command.RequestingUserId,
            ActorType.User,
            AuditEventTypes.ServiceAccountRevoked,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: sa.Id,
            resourceType: "ServiceAccount");
        await auditRepo.AppendAsync(auditEntry, ct);
    }
}
