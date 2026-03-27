namespace Heimdall.Application.Queries;

public record GetAuditLogQuery(
    Guid VaultId,
    Guid RequestingUserId,
    string? EventType = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Skip = 0,
    int Take = 50);
