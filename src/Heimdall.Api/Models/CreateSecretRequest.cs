using Heimdall.Domain.Enums;

namespace Heimdall.Api.Models;

public record CreateSecretRequest(
    string Name,
    SecretType SecretType,
    string CiphertextBase64,
    string IvBase64,
    string TagBase64,
    string? MetadataJson = null);
