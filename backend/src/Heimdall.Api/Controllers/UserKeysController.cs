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
    IUserPublicKeyRepository keyRepo,
    IVaultMemberRepository vaultMemberRepo) : ControllerBase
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

    [HttpGet("wrapped-veks")]
    public async Task<IActionResult> GetAllWrappedVeks(CancellationToken ct)
    {
        var memberships = await vaultMemberRepo.GetByUserIdAsync(currentUser.UserId, ct);
        var result = memberships.Select(m => new { m.VaultId, m.WrappedVekBase64 });
        return Ok(result);
    }

    [HttpPost("rotate")]
    public async Task<IActionResult> RotateKey(
        [FromBody] RotateKeyRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.KeySpki))
            return BadRequest(new { error = "keySpki is required." });

        // 1. Deactivate all existing active keys
        var existingKeys = await keyRepo.GetActiveByUserIdAsync(currentUser.UserId, ct);
        foreach (var k in existingKeys)
            k.Deactivate();

        // 2. Register the new public key
        var newKey = new UserPublicKey(currentUser.UserId, request.KeySpki, request.Algorithm);
        await keyRepo.AddAsync(newKey, ct);

        // 3. Update all wrapped VEKs
        var memberships = await vaultMemberRepo.GetByUserIdAsync(currentUser.UserId, ct);
        var vekLookup = request.ReWrappedVeks.ToDictionary(v => v.VaultId, v => v.WrappedVek);

        foreach (var membership in memberships)
        {
            if (!vekLookup.TryGetValue(membership.VaultId, out var newWrappedVek))
                return BadRequest(new { error = $"Missing re-wrapped VEK for vault {membership.VaultId}." });
            membership.UpdateWrappedVek(newWrappedVek);
        }

        await keyRepo.SaveChangesAsync(ct);
        return Ok(new { keyId = newKey.Id });
    }
}
