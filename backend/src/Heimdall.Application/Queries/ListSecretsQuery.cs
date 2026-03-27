namespace Heimdall.Application.Queries;

public record ListSecretsQuery(Guid VaultId, Guid UserId);
