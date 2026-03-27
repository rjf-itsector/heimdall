using System.Security.Claims;
using System.Text.Json;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Microsoft.AspNetCore.Authentication;

namespace Heimdall.Api.Authentication;

public class OidcClaimsTransformation(
    IUserRepository userRepo,
    IOrganisationRepository orgRepo,
    ILogger<OidcClaimsTransformation> logger) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var identity = principal.Identity as ClaimsIdentity;
        if (identity is null || !identity.IsAuthenticated)
            return principal;

        // Already transformed in this request?
        if (identity.HasClaim(c => c.Type == "uid"))
            return principal;

        var subject = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value
                   ?? identity.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(subject))
            return principal;

        var user = await userRepo.GetByOidcSubjectAsync(subject);

        if (user is null)
        {
            // Subject not found – the IdP may have reassigned a new subject to the same user.
            // Try to match by email within the default organisation to avoid duplicates.
            var email = identity.FindFirst(ClaimTypes.Email)?.Value
                     ?? identity.FindFirst("email")?.Value;
            if (!string.IsNullOrEmpty(email))
            {
                var org = await GetOrCreateDefaultOrgAsync();
                user = await userRepo.GetByEmailAsync(org.Id, email);
                if (user is not null)
                {
                    user.UpdateOidcSubject(subject);
                    await userRepo.SaveChangesAsync();
                    logger.LogInformation(
                        "Updated OIDC subject for user {UserId} ({Email}) to {Subject}",
                        user.Id, email, subject);
                }
            }
        }

        if (user is null)
        {
            user = await ProvisionUserAsync(identity, subject);
            logger.LogInformation("Auto-provisioned user {UserId} for OIDC subject {Subject}", user.Id, subject);
        }
        else
        {
            // Sync admin status from token on each login
            var isAdminInToken = HasOrgAdminRole(identity);
            if (user.IsOrgAdmin != isAdminInToken)
            {
                user.SetOrgAdmin(isAdminInToken);
                await userRepo.SaveChangesAsync();
            }
        }

        identity.AddClaim(new Claim("uid", user.Id.ToString()));
        identity.AddClaim(new Claim("orgId", user.OrganisationId.ToString()));
        identity.AddClaim(new Claim("isOrgAdmin", user.IsOrgAdmin.ToString().ToLowerInvariant()));

        return principal;
    }

    private async Task<User> ProvisionUserAsync(ClaimsIdentity identity, string subject)
    {
        var email = identity.FindFirst(ClaimTypes.Email)?.Value
                 ?? identity.FindFirst("email")?.Value
                 ?? "";

        var displayName = identity.FindFirst("name")?.Value
                       ?? identity.FindFirst(ClaimTypes.Name)?.Value
                       ?? subject;

        var org = await GetOrCreateDefaultOrgAsync();

        var user = new User(org.Id, email, displayName, subject);

        if (HasOrgAdminRole(identity))
            user.SetOrgAdmin(true);

        await userRepo.AddAsync(user);
        await userRepo.SaveChangesAsync();
        return user;
    }

    private async Task<Organisation> GetOrCreateDefaultOrgAsync()
    {
        var org = await orgRepo.GetFirstAsync();
        if (org is not null)
            return org;

        org = new Organisation("Default");
        await orgRepo.AddAsync(org);
        await orgRepo.SaveChangesAsync();
        return org;
    }

    private static bool HasOrgAdminRole(ClaimsIdentity identity)
    {
        // Keycloak puts realm roles in the "realm_access" JSON claim
        var realmAccess = identity.FindFirst("realm_access")?.Value;
        if (!string.IsNullOrEmpty(realmAccess))
        {
            try
            {
                using var doc = JsonDocument.Parse(realmAccess);
                if (doc.RootElement.TryGetProperty("roles", out var roles))
                {
                    foreach (var role in roles.EnumerateArray())
                    {
                        if (string.Equals(role.GetString(), "org-admin", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch (JsonException)
            {
                // Ignore malformed claim
            }
        }

        // Also check standard role claims
        return identity.HasClaim(ClaimTypes.Role, "org-admin")
            || identity.HasClaim("role", "org-admin");
    }
}
