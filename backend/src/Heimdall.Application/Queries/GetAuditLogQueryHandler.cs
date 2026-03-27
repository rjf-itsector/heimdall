using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetAuditLogQueryHandler(
    IVaultRepository vaultRepo,
    IVaultMemberRepository memberRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<PagedResult<AuditLogEntryDto>> Handle(GetAuditLogQuery query, CancellationToken ct = default)
    {
        var vault = await vaultRepo.GetByIdAsync(query.VaultId, ct)
            ?? throw new NotFoundException($"Vault {query.VaultId} not found.");

        var member = await memberRepo.GetByVaultAndUserAsync(query.VaultId, query.RequestingUserId, ct)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        if (member.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot view the audit log.");

        var take = Math.Min(query.Take, 100);

        var (items, total) = await auditRepo.ListByVaultIdAsync(
            query.VaultId, query.EventType, query.FromDate, query.ToDate,
            query.Skip, take, ct);

        var dtos = items.Select(e => new AuditLogEntryDto(
            e.Id, e.SequenceNumber, e.Action, e.ActorId, e.ActorType,
            e.ResourceId, e.ResourceType, e.DetailJson, e.EntryHmac, e.CreatedAt))
            .ToList();

        return new PagedResult<AuditLogEntryDto>(dtos, total, query.Skip, take);
    }
}
