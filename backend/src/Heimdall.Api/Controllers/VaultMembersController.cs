using Heimdall.Api.Models;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Enums;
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
    RemoveMemberCommandHandler removeHandler,
    IVaultRepository vaultRepo,
    IUserPublicKeyRepository userPublicKeyRepo) : ControllerBase
{
    [HttpGet("{userId:guid}/public-key")]
    public async Task<IActionResult> GetMemberPublicKey(Guid vaultId, Guid userId, CancellationToken ct)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(vaultId, ct);
        if (vault is null) return NotFound();

        var caller = vault.Members.FirstOrDefault(m => m.UserId == currentUser.UserId);
        if (caller is null) return StatusCode(StatusCodes.Status403Forbidden);

        if (caller.Role == VaultRole.Reader)
            return StatusCode(StatusCodes.Status403Forbidden);

        var keys = await userPublicKeyRepo.GetActiveByUserIdAsync(userId, ct);
        if (keys.Count == 0) return NotFound();

        return Ok(new { publicKeySpki = keys[0].KeyPem });
    }

    [HttpGet("my-key")]
    public async Task<IActionResult> GetMyWrappedVek(Guid vaultId, CancellationToken ct)
    {
        var vault = await vaultRepo.GetByIdWithMembersAsync(vaultId, ct);
        if (vault is null) return NotFound();

        var member = vault.Members.FirstOrDefault(m => m.UserId == currentUser.UserId);
        if (member is null) return StatusCode(StatusCodes.Status403Forbidden);

        return Ok(new { wrappedVekBase64 = member.WrappedVekBase64 });
    }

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
