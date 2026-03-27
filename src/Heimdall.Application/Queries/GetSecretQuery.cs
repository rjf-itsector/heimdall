namespace Heimdall.Application.Queries;

public record GetSecretQuery(Guid SecretId, Guid VaultId, Guid UserId);
