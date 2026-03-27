namespace Heimdall.Application.Queries.ServiceAccounts;

public record ListServiceAccountsQuery(Guid VaultId, Guid RequestingUserId);
