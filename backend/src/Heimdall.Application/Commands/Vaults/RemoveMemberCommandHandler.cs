using Heimdall.Application.Constants;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Vaults;

public class RemoveMemberCommandHandler(
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IAuditLogRepository auditRepo)
{
    public async Task Handle(RemoveMemberCommand command, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(command.VaultId, ct)
            ?? throw new NotFoundException($"Vault {command.VaultId} not found.");

        var target = vault.Members.FirstOrDefault(m => m.UserId == command.TargetUserId)
            ?? throw new NotFoundException("Target user is not a member of this vault.");

        var isOwner = vault.Members.Any(m => m.UserId == command.RequestingUserId && m.Role == VaultRole.Owner);
        var isSelf = command.RequestingUserId == command.TargetUserId;

        if (!isOwner && !isSelf)
            throw new ForbiddenException("Only Owners can remove other members.");

        if (target.Role == VaultRole.Owner)
        {
            var ownerCount = vault.Members.Count(m => m.Role == VaultRole.Owner);
            if (ownerCount <= 1)
                throw new DomainException("Cannot remove the last Owner.");
        }

        await memberRepo.RemoveAsync(target, ct);
        await memberRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            vault.OrganisationId,
            command.RequestingUserId,
            ActorType.User,
            AuditEventTypes.MemberRemoved,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: command.TargetUserId,
            resourceType: "User");
        await auditRepo.AppendAsync(auditEntry, ct);
    }
}
