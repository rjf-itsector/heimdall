namespace Heimdall.Api.Models;

public record UpdateSecretRequest(
    string CiphertextBase64,
    string IvBase64,
    string TagBase64,
    string? MetadataJson = null);
