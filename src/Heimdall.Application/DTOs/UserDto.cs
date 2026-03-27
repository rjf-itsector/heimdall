namespace Heimdall.Application.DTOs;

public record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    bool IsOrgAdmin,
    DateTime CreatedAt);
