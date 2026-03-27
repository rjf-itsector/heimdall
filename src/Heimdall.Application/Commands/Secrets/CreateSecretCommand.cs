using Heimdall.Domain.Enums;

namespace Heimdall.Application.Commands.Secrets;

public record CreateSecretCommand(
    Guid VaultId,
    Guid UserId,
    string Name,
    SecretType Type,
    string CiphertextBase64,
    string IvBase64,
    string TagBase64,
    string? MetadataJson = null);
