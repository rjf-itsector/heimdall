namespace Heimdall.Application.Commands.Vaults;

public record RemoveMemberCommand(
    Guid VaultId,
    Guid RequestingUserId,
    Guid TargetUserId);
