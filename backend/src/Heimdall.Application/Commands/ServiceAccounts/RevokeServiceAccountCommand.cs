namespace Heimdall.Application.Commands.ServiceAccounts;

public record RevokeServiceAccountCommand(
    Guid ServiceAccountId,
    Guid VaultId,
    Guid RequestingUserId,
    Guid OrganisationId);
