using Heimdall.Domain.Entities;

namespace Heimdall.Application.Services;

public interface IAuditLogIntegrityService
{
    string ComputeHmac(string? previousHmac, string action, Guid actorId, Guid? resourceId, DateTime createdAt);
    Task<bool> VerifyChainAsync(IReadOnlyList<AuditLogEntry> entries);
}
