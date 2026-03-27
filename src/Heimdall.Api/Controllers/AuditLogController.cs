using Heimdall.Application.Interfaces;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Application.Services;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Authorize]
public class AuditLogController(
    ICurrentUserService currentUser,
    GetAuditLogQueryHandler auditHandler,
    GetOrganisationAuditLogQueryHandler orgAuditHandler,
    IAuditLogRepository auditRepo,
    IAuditLogIntegrityService integrityService) : ControllerBase
{
    [HttpGet("api/vaults/{vaultId}/audit")]
    public async Task<IActionResult> GetVaultAudit(
        Guid vaultId,
        [FromQuery] string? eventType = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            var query = new GetAuditLogQuery(vaultId, currentUser.UserId, eventType, from, to, skip, take);
            var result = await auditHandler.Handle(query, ct);
            return Ok(result);
        }
        catch (NotFoundException e)
        {
            return NotFound(new { error = e.Message });
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpGet("api/vaults/{vaultId}/audit/verify")]
    public async Task<IActionResult> VerifyVaultAuditChain(Guid vaultId, CancellationToken ct = default)
    {
        try
        {
            var entries = await auditRepo.GetByVaultIdOrderedAsync(vaultId, ct);
            var isValid = await integrityService.VerifyChainAsync(entries);
            return Ok(new { isValid });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { error = e.Message });
        }
    }

    [HttpGet("api/organisations/{organisationId}/audit")]
    public async Task<IActionResult> GetOrganisationAudit(
        Guid organisationId,
        [FromQuery] string? eventType = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            var query = new GetOrganisationAuditLogQuery(organisationId, currentUser.UserId, eventType, from, to, skip, take);
            var result = await orgAuditHandler.Handle(query, ct);
            return Ok(result);
        }
        catch (NotFoundException e)
        {
            return NotFound(new { error = e.Message });
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }
}
