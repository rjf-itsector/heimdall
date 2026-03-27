namespace Heimdall.Application.Queries;

public record GetVaultQuery(Guid VaultId, Guid RequestingUserId);
