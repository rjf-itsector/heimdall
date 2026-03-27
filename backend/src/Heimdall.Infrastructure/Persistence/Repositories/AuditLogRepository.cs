using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Heimdall.Infrastructure.Persistence.Repositories;

public class AuditLogRepository(HeimdallDbContext context) : IAuditLogRepository
{
    public async Task AppendAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await context.AuditLog.AddAsync(entry, ct);
        await context.SaveChangesAsync(ct);
    }

    public Task<List<AuditLogEntry>> GetByVaultIdAsync(Guid vaultId, int skip, int take, CancellationToken ct = default)
        => context.AuditLog
            .Where(e => e.VaultId == vaultId)
            .OrderByDescending(e => e.SequenceNumber)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

    public Task<List<AuditLogEntry>> GetByOrganisationIdAsync(Guid orgId, int skip, int take, CancellationToken ct = default)
        => context.AuditLog
            .Where(e => e.OrganisationId == orgId)
            .OrderByDescending(e => e.SequenceNumber)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

    public async Task<long> GetLastSequenceNumberAsync(CancellationToken ct = default)
    {
        var entry = await context.AuditLog
            .OrderByDescending(e => e.SequenceNumber)
            .FirstOrDefaultAsync(ct);
        return entry?.SequenceNumber ?? 0L;
    }

    public async Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> ListByVaultIdAsync(
        Guid vaultId, string? eventType, DateTime? from, DateTime? to,
        int skip, int take, CancellationToken ct = default)
    {
        var query = context.AuditLog
            .Where(e => e.VaultId == vaultId);

        if (!string.IsNullOrEmpty(eventType))
            query = query.Where(e => e.Action == eventType);
        if (from.HasValue)
            query = query.Where(e => e.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(e => e.CreatedAt <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> ListByOrganisationIdAsync(
        Guid orgId, string? eventType, DateTime? from, DateTime? to,
        int skip, int take, CancellationToken ct = default)
    {
        var query = context.AuditLog
            .Where(e => e.OrganisationId == orgId);

        if (!string.IsNullOrEmpty(eventType))
            query = query.Where(e => e.Action == eventType);
        if (from.HasValue)
            query = query.Where(e => e.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(e => e.CreatedAt <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<List<AuditLogEntry>> GetByVaultIdOrderedAsync(Guid vaultId, CancellationToken ct = default)
        => context.AuditLog
            .Where(e => e.VaultId == vaultId)
            .OrderBy(e => e.SequenceNumber)
            .ToListAsync(ct);
}
