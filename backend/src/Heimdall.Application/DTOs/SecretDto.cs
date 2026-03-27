using Heimdall.Domain.Enums;

namespace Heimdall.Application.DTOs;

public record SecretSummaryDto(
    Guid Id,
    Guid VaultId,
    string Name,
    SecretType Type,
    DateTime CreatedAt);

public record SecretDto(
    Guid Id,
    Guid VaultId,
    string Name,
    SecretType Type,
    DateTime CreatedAt,
    string? CiphertextBase64,
    string? IvBase64,
    string? TagBase64);

public record SecretVersionDto(
    Guid Id,
    int VersionNumber,
    string CiphertextBase64,
    string IvBase64,
    string TagBase64,
    string? MetadataJson,
    DateTime CreatedAt);
