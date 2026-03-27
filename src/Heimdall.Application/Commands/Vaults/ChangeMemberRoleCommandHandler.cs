using Heimdall.Application.Constants;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Vaults;

public class ChangeMemberRoleCommandHandler(
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IAuditLogRepository auditRepo)
{
    public async Task Handle(ChangeMemberRoleCommand command, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(command.VaultId, ct)
            ?? throw new NotFoundException($"Vault {command.VaultId} not found.");

        var requester = vault.Members.FirstOrDefault(m => m.UserId == command.RequestingUserId)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        if (requester.Role != VaultRole.Owner)
            throw new ForbiddenException("Only Owners can change member roles.");

        var target = vault.Members.FirstOrDefault(m => m.UserId == command.TargetUserId)
            ?? throw new NotFoundException("Target user is not a member of this vault.");

        if (target.Role == VaultRole.Owner && command.NewRole != VaultRole.Owner)
        {
            var ownerCount = vault.Members.Count(m => m.Role == VaultRole.Owner);
            if (ownerCount <= 1)
                throw new DomainException("Cannot demote the last Owner.");
        }

        target.UpdateRole(command.NewRole);
        await memberRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            vault.OrganisationId,
            command.RequestingUserId,
            ActorType.User,
            AuditEventTypes.MemberRoleChanged,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: command.TargetUserId,
            resourceType: "User");
        await auditRepo.AppendAsync(auditEntry, ct);
    }
}
