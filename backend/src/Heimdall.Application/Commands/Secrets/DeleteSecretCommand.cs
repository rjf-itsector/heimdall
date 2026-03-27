namespace Heimdall.Application.Commands.Secrets;

public record DeleteSecretCommand(Guid SecretId, Guid VaultId, Guid UserId);
