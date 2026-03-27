using Heimdall.Api.Models;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Queries;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/vaults")]
[Authorize]
public class VaultsController(
    ICurrentUserService currentUser,
    CreateVaultCommandHandler createHandler,
    GetVaultQueryHandler getHandler,
    ListVaultsQueryHandler listHandler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateVault([FromBody] CreateVaultRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "name is required." });

        var creatorWvek = request.MembersWvek?.FirstOrDefault(m => m.UserId == currentUser.UserId)?.WrappedVek;
        if (creatorWvek is null)
            return BadRequest(new { error = "Creator's WVEK must be in membersWvek." });

        try
        {
            var command = new CreateVaultCommand(
                currentUser.UserId,
                currentUser.OrganisationId,
                request.Name,
                request.Description,
                request.WrappedVekForServer,
                creatorWvek);
            var vault = await createHandler.Handle(command, ct);
            return CreatedAtAction(nameof(GetVault), new { id = vault.Id }, vault);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ListVaults(CancellationToken ct)
    {
        var vaults = await listHandler.Handle(new ListVaultsQuery(currentUser.UserId), ct);
        return Ok(vaults);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetVault(Guid id, CancellationToken ct)
    {
        try
        {
            var vault = await getHandler.Handle(new GetVaultQuery(id, currentUser.UserId), ct);
            return Ok(vault);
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
