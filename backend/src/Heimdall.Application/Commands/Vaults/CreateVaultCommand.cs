namespace Heimdall.Application.Commands.Vaults;

public record MemberWvek(Guid UserId, string WrappedVek);

public record CreateVaultCommand(
    Guid UserId,
    Guid OrganisationId,
    string Name,
    string? Description,
    string WrappedVekForServer,
    string WrappedVekForCreator);
