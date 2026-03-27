using Heimdall.Api.Models;
using Heimdall.Application.Commands.ServiceAccounts;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Queries.ServiceAccounts;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/vaults/{vaultId:guid}/service-accounts")]
[Authorize]
public class ServiceAccountsController(
    ICurrentUserService currentUser,
    CreateServiceAccountCommandHandler createHandler,
    RevokeServiceAccountCommandHandler revokeHandler,
    ListServiceAccountsQueryHandler listHandler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateServiceAccount(
        Guid vaultId,
        [FromBody] CreateServiceAccountRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "name is required." });

        try
        {
            var command = new CreateServiceAccountCommand(
                vaultId,
                currentUser.UserId,
                currentUser.OrganisationId,
                request.Name,
                request.Description,
                request.Type);
            var result = await createHandler.Handle(command, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ListServiceAccounts(Guid vaultId, CancellationToken ct)
    {
        try
        {
            var result = await listHandler.Handle(new ListServiceAccountsQuery(vaultId, currentUser.UserId), ct);
            return Ok(result);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpDelete("{saId:guid}")]
    public async Task<IActionResult> RevokeServiceAccount(Guid vaultId, Guid saId, CancellationToken ct)
    {
        try
        {
            var command = new RevokeServiceAccountCommand(
                saId, vaultId, currentUser.UserId, currentUser.OrganisationId);
            await revokeHandler.Handle(command, ct);
            return NoContent();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
