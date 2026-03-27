using Heimdall.Domain.Enums;

namespace Heimdall.Application.DTOs;

public record VaultDto(
    Guid Id,
    Guid OrganisationId,
    string Name,
    string? Description,
    DateTime CreatedAt,
    List<VaultMemberDto> Members);

public record VaultMemberDto(Guid UserId, VaultRole Role, DateTime AddedAt);
