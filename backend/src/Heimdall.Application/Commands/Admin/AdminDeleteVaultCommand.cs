namespace Heimdall.Application.Commands.Admin;

public record AdminDeleteVaultCommand(
    Guid RequestingUserId,
    Guid OrganisationId,
    Guid VaultId);
