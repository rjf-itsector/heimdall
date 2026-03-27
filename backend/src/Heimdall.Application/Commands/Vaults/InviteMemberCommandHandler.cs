using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Vaults;

public class InviteMemberCommandHandler(
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IUserRepository userRepo,
    IUserPublicKeyRepository userPublicKeyRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<VaultMemberDto> Handle(InviteMemberCommand command, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(command.VaultId, ct)
            ?? throw new NotFoundException($"Vault {command.VaultId} not found.");

        var inviter = vault.Members.FirstOrDefault(m => m.UserId == command.InvitingUserId)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        if (inviter.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot invite members.");

        if (inviter.Role == VaultRole.Manager && command.Role == VaultRole.Owner)
            throw new ForbiddenException("Managers cannot invite members as Owner.");

        if (vault.Members.Any(m => m.UserId == command.TargetUserId))
            throw new ConflictException("User is already a member of this vault.");

        var targetKeys = await userPublicKeyRepo.GetActiveByUserIdAsync(command.TargetUserId, ct);
        if (targetKeys.Count == 0)
            throw new ForbiddenException("Target user must have a registered public key.");

        var member = new VaultMember(command.VaultId, command.TargetUserId, command.Role,
            command.WrappedVekForNewMember, command.InvitingUserId);
        await memberRepo.AddAsync(member, ct);
        await memberRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            vault.OrganisationId,
            command.InvitingUserId,
            ActorType.User,
            AuditEventTypes.MemberInvited,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: command.TargetUserId,
            resourceType: "User");
        await auditRepo.AppendAsync(auditEntry, ct);

        var targetUser = await userRepo.GetByIdAsync(command.TargetUserId, ct);

        return new VaultMemberDto(member.UserId, targetUser?.DisplayName ?? "", targetUser?.Email ?? "", member.Role, member.AddedAt);
    }
}
