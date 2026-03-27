using Heimdall.Domain.Enums;

namespace Heimdall.Application.DTOs;

public record AuditLogEntryDto(
    long Id,
    long SequenceNumber,
    string Action,
    Guid ActorId,
    ActorType ActorType,
    Guid? ResourceId,
    string? ResourceType,
    string? DetailJson,
    string EntryHmac,
    DateTime CreatedAt);
