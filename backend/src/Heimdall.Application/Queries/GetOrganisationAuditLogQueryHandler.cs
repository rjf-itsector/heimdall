using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries;

public class GetOrganisationAuditLogQueryHandler(
    IUserRepository userRepo,
    IAuditLogRepository auditRepo)
{
    public async Task<PagedResult<AuditLogEntryDto>> Handle(GetOrganisationAuditLogQuery query, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(query.RequestingUserId, ct)
            ?? throw new NotFoundException("User not found.");

        if (user.OrganisationId != query.OrganisationId)
            throw new ForbiddenException("Access denied.");

        var take = Math.Min(query.Take, 100);

        var (items, total) = await auditRepo.ListByOrganisationIdAsync(
            query.OrganisationId, query.EventType, query.FromDate, query.ToDate,
            query.Skip, take, ct);

        var dtos = items.Select(e => new AuditLogEntryDto(
            e.Id, e.SequenceNumber, e.Action, e.ActorId, e.ActorType,
            e.ResourceId, e.ResourceType, e.DetailJson, e.EntryHmac, e.CreatedAt))
            .ToList();

        return new PagedResult<AuditLogEntryDto>(dtos, total, query.Skip, take);
    }
}
