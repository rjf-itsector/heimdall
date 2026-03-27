namespace Heimdall.Application.Queries;

public record GetSecretVersionQuery(Guid SecretId, Guid VaultId, Guid UserId, Guid VersionId);
