using Heimdall.Domain.Enums;

namespace Heimdall.Application.Commands.Vaults;

public record InviteMemberCommand(
    Guid VaultId,
    Guid InvitingUserId,
    Guid TargetUserId,
    VaultRole Role,
    string WrappedVekForNewMember);
