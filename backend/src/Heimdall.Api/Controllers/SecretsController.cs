using Heimdall.Api.Models;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Queries;
using Heimdall.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/vaults/{vaultId:guid}/secrets")]
[Authorize]
public class SecretsController(
    ICurrentUserService currentUser,
    CreateSecretCommandHandler createHandler,
    UpdateSecretCommandHandler updateHandler,
    DeleteSecretCommandHandler deleteHandler,
    GetSecretQueryHandler getHandler,
    ListSecretsQueryHandler listHandler,
    GetSecretVersionsQueryHandler versionsHandler,
    GetSecretVersionQueryHandler versionHandler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateSecret(Guid vaultId, [FromBody] CreateSecretRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "name is required." });

        if (string.IsNullOrWhiteSpace(request.CiphertextBase64))
            return BadRequest(new { error = "ciphertextBase64 is required." });

        if (string.IsNullOrWhiteSpace(request.IvBase64))
            return BadRequest(new { error = "ivBase64 is required." });

        if (string.IsNullOrWhiteSpace(request.TagBase64))
            return BadRequest(new { error = "tagBase64 is required." });

        try
        {
            var command = new CreateSecretCommand(
                vaultId, currentUser.UserId,
                request.Name, request.SecretType,
                request.CiphertextBase64, request.IvBase64, request.TagBase64,
                request.MetadataJson);
            var result = await createHandler.Handle(command, ct);
            return CreatedAtAction(nameof(GetSecret), new { vaultId, id = result.Id }, result);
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

    [HttpGet]
    public async Task<IActionResult> ListSecrets(Guid vaultId, CancellationToken ct)
    {
        try
        {
            var result = await listHandler.Handle(new ListSecretsQuery(vaultId, currentUser.UserId), ct);
            return Ok(result);
        }
        catch (ForbiddenException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSecret(Guid vaultId, Guid id, CancellationToken ct)
    {
        try
        {
            var result = await getHandler.Handle(new GetSecretQuery(id, vaultId, currentUser.UserId), ct);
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

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSecret(Guid vaultId, Guid id, [FromBody] UpdateSecretRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CiphertextBase64))
            return BadRequest(new { error = "ciphertextBase64 is required." });

        if (string.IsNullOrWhiteSpace(request.IvBase64))
            return BadRequest(new { error = "ivBase64 is required." });

        if (string.IsNullOrWhiteSpace(request.TagBase64))
            return BadRequest(new { error = "tagBase64 is required." });

        try
        {
            var command = new UpdateSecretCommand(
                id, vaultId, currentUser.UserId,
                request.CiphertextBase64, request.IvBase64, request.TagBase64,
                request.MetadataJson);
            var result = await updateHandler.Handle(command, ct);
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

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSecret(Guid vaultId, Guid id, CancellationToken ct)
    {
        try
        {
            var command = new DeleteSecretCommand(id, vaultId, currentUser.UserId);
            await deleteHandler.Handle(command, ct);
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

    [HttpGet("{id:guid}/versions/{versionId:guid}")]
    public async Task<IActionResult> GetSecretVersion(Guid vaultId, Guid id, Guid versionId, CancellationToken ct)
    {
        try
        {
            var result = await versionHandler.Handle(new GetSecretVersionQuery(id, vaultId, currentUser.UserId, versionId), ct);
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

    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> GetSecretVersions(Guid vaultId, Guid id, CancellationToken ct)
    {
        try
        {
            var result = await versionsHandler.Handle(new GetSecretVersionsQuery(id, vaultId, currentUser.UserId), ct);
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
