using Heimdall.Api.Models;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/vaults/{vaultId:guid}/members")]
[Authorize]
public class VaultMembersController(
    ICurrentUserService currentUser,
    InviteMemberCommandHandler inviteHandler,
    ChangeMemberRoleCommandHandler changeRoleHandler,
    RemoveMemberCommandHandler removeHandler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> InviteMember(Guid vaultId, [FromBody] InviteMemberRequest request, CancellationToken ct)
    {
        try
        {
            var command = new InviteMemberCommand(vaultId, currentUser.UserId, request.UserId, request.Role, request.WrappedVek);
            var member = await inviteHandler.Handle(command, ct);
            return StatusCode(StatusCodes.Status201Created, member);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (ConflictException)
        {
            return Conflict();
        }
    }

    [HttpPut("{userId:guid}")]
    public async Task<IActionResult> ChangeMemberRole(Guid vaultId, Guid userId, [FromBody] ChangeMemberRoleRequest request, CancellationToken ct)
    {
        try
        {
            var command = new ChangeMemberRoleCommand(vaultId, currentUser.UserId, userId, request.NewRole);
            await changeRoleHandler.Handle(command, ct);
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
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid vaultId, Guid userId, CancellationToken ct)
    {
        try
        {
            var command = new RemoveMemberCommand(vaultId, currentUser.UserId, userId);
            await removeHandler.Handle(command, ct);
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
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
