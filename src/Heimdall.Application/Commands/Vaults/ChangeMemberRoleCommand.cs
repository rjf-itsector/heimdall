using Heimdall.Domain.Enums;

namespace Heimdall.Application.Commands.Vaults;

public record ChangeMemberRoleCommand(
    Guid VaultId,
    Guid RequestingUserId,
    Guid TargetUserId,
    VaultRole NewRole);
