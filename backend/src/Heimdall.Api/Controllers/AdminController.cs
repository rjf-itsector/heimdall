using Heimdall.Api.Models;
using Heimdall.Application.Commands.Admin;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Queries;
using Heimdall.Application.Queries.Admin;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "OrgAdmin")]
public class AdminController(
    ICurrentUserService currentUser,
    ListUsersQueryHandler listUsersHandler,
    GetUserQueryHandler getUserHandler,
    UpdateUserStatusCommandHandler updateUserStatusHandler,
    AdminListVaultsQueryHandler adminListVaultsHandler,
    AdminDeleteVaultCommandHandler adminDeleteVaultHandler,
    GetOrganisationAuditLogQueryHandler orgAuditHandler) : ControllerBase
{
    // ─── Users ────────────────────────────────────────────────────────────────

    [HttpGet("users")]
    public async Task<IActionResult> ListUsers(
        [FromQuery] bool? isActive,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            var result = await listUsersHandler.Handle(
                new ListUsersQuery(currentUser.UserId, currentUser.OrganisationId, isActive, skip, take), ct);
            return Ok(result);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpGet("users/{id:guid}")]
    public async Task<IActionResult> GetUser(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await getUserHandler.Handle(
                new GetUserQuery(currentUser.UserId, currentUser.OrganisationId, id), ct);
            return Ok(result);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpPatch("users/{id:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(
        Guid id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await updateUserStatusHandler.Handle(
                new UpdateUserStatusCommand(currentUser.UserId, currentUser.OrganisationId, id, request.IsActive), ct);
            return Ok(result);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    // ─── Vaults ───────────────────────────────────────────────────────────────

    [HttpGet("vaults")]
    public async Task<IActionResult> ListVaults(CancellationToken ct)
    {
        try
        {
            var result = await adminListVaultsHandler.Handle(
                new AdminListVaultsQuery(currentUser.UserId, currentUser.OrganisationId), ct);
            return Ok(result);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpDelete("vaults/{id:guid}")]
    public async Task<IActionResult> DeleteVault(Guid id, CancellationToken ct)
    {
        try
        {
            await adminDeleteVaultHandler.Handle(
                new AdminDeleteVaultCommand(currentUser.UserId, currentUser.OrganisationId, id), ct);
            return NoContent();
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    // ─── Audit ────────────────────────────────────────────────────────────────

    [HttpGet("audit")]
    public async Task<IActionResult> GetAuditLog(
        [FromQuery] string? eventType,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        try
        {
            var result = await orgAuditHandler.Handle(
                new GetOrganisationAuditLogQuery(
                    currentUser.OrganisationId,
                    currentUser.UserId,
                    eventType, fromDate, toDate, skip, take), ct);
            return Ok(result);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }
}
