using System.Security.Claims;
using Heimdall.Api.Authentication;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/integration/vaults/{vaultId:guid}")]
[Authorize(Policy = "ApiKeyPolicy")]
[EnableRateLimiting("integration")]
public class IntegrationController(ISecretRepository secretRepo) : ControllerBase
{
    private bool TryGetSaVaultId(out Guid saVaultId)
    {
        var claim = User.FindFirst("sa_vault_id")?.Value;
        return Guid.TryParse(claim, out saVaultId);
    }

    private bool IsReadWrite()
    {
        var typeClaim = User.FindFirst("sa_type")?.Value;
        return typeClaim == ServiceAccountType.ReadWrite.ToString();
    }

    [HttpGet("secrets")]
    public async Task<IActionResult> ListSecrets(Guid vaultId, CancellationToken ct)
    {
        if (!TryGetSaVaultId(out var saVaultId) || saVaultId != vaultId)
            return StatusCode(StatusCodes.Status403Forbidden);

        var secrets = await secretRepo.GetByVaultIdAsync(vaultId, ct);
        var dtos = secrets.Select(s => new SecretSummaryDto(s.Id, s.VaultId, s.Name, s.Type, s.CreatedAt));
        return Ok(dtos);
    }

    [HttpGet("secrets/{secretId:guid}")]
    public async Task<IActionResult> GetSecret(Guid vaultId, Guid secretId, CancellationToken ct)
    {
        if (!TryGetSaVaultId(out var saVaultId) || saVaultId != vaultId)
            return StatusCode(StatusCodes.Status403Forbidden);

        var secret = await secretRepo.GetByIdAsync(secretId, ct);
        if (secret is null || secret.VaultId != vaultId)
            return NotFound();

        var latestVersion = await secretRepo.GetLatestVersionAsync(secretId, ct);

        var dto = new SecretDto(
            secret.Id, secret.VaultId, secret.Name, secret.Type, secret.CreatedAt,
            latestVersion?.CiphertextBase64,
            latestVersion?.IvBase64,
            latestVersion?.TagBase64);
        return Ok(dto);
    }
}
