using Heimdall.Domain.Entities;

namespace Heimdall.Application.Interfaces.Persistence;

public interface IAuditLogRepository
{
    Task AppendAsync(AuditLogEntry entry, CancellationToken ct = default);
    Task<List<AuditLogEntry>> GetByVaultIdAsync(Guid vaultId, int skip, int take, CancellationToken ct = default);
    Task<List<AuditLogEntry>> GetByOrganisationIdAsync(Guid orgId, int skip, int take, CancellationToken ct = default);
    Task<long> GetLastSequenceNumberAsync(CancellationToken ct = default);

    Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> ListByVaultIdAsync(
        Guid vaultId, string? eventType, DateTime? from, DateTime? to,
        int skip, int take, CancellationToken ct = default);

    Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> ListByOrganisationIdAsync(
        Guid orgId, string? eventType, DateTime? from, DateTime? to,
        int skip, int take, CancellationToken ct = default);

    Task<List<AuditLogEntry>> GetByVaultIdOrderedAsync(Guid vaultId, CancellationToken ct = default);
}
