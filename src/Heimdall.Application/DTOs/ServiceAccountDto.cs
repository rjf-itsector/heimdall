using Heimdall.Domain.Enums;

namespace Heimdall.Application.DTOs;

public record ServiceAccountDto(
    Guid Id,
    Guid VaultId,
    string Name,
    string? Description,
    ServiceAccountType Type,
    bool IsActive,
    DateTime CreatedAt);

public record ServiceAccountCreatedDto(
    Guid Id,
    Guid VaultId,
    string Name,
    string? Description,
    ServiceAccountType Type,
    bool IsActive,
    DateTime CreatedAt,
    string ApiKey) : ServiceAccountDto(Id, VaultId, Name, Description, Type, IsActive, CreatedAt);
