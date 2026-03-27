using Heimdall.Api.Models;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/users/me/keys")]
[Authorize]
public class UserKeysController(
    ICurrentUserService currentUser,
    IUserPublicKeyRepository keyRepo) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> RegisterKey(
        [FromBody] RegisterKeyRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.KeySpki))
            return BadRequest(new { error = "keySpki is required." });

        var key = new UserPublicKey(currentUser.UserId, request.KeySpki, request.Algorithm);
        await keyRepo.AddAsync(key, ct);
        await keyRepo.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetKeys), null, new { keyId = key.Id });
    }

    [HttpGet]
    public async Task<IActionResult> GetKeys(CancellationToken ct)
    {
        var keys = await keyRepo.GetActiveByUserIdAsync(currentUser.UserId, ct);
        return Ok(keys.Select(k => new { k.Id, k.Algorithm, k.CreatedAt }));
    }

    [HttpDelete("{keyId:guid}")]
    public async Task<IActionResult> DeactivateKey(Guid keyId, CancellationToken ct)
    {
        var key = await keyRepo.GetByIdAndUserIdAsync(keyId, currentUser.UserId, ct);
        if (key is null)
            return NotFound();

        key.Deactivate();
        await keyRepo.SaveChangesAsync(ct);
        return NoContent();
    }
}
