namespace Heimdall.Application.Queries;

public record GetSecretVersionsQuery(Guid SecretId, Guid VaultId, Guid UserId);
