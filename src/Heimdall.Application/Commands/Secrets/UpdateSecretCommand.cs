namespace Heimdall.Application.Commands.Secrets;

public record UpdateSecretCommand(
    Guid SecretId,
    Guid VaultId,
    Guid UserId,
    string CiphertextBase64,
    string IvBase64,
    string TagBase64,
    string? MetadataJson = null);
