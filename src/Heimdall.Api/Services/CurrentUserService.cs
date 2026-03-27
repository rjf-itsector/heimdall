using System.Security.Claims;
using Heimdall.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Heimdall.Api.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue("uid")
                ?? throw new InvalidOperationException("Claim 'uid' not found in current user identity.");
            return Guid.Parse(value);
        }
    }

    public Guid OrganisationId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue("orgId")
                ?? throw new InvalidOperationException("Claim 'orgId' not found in current user identity.");
            return Guid.Parse(value);
        }
    }

    public string OidcSubject =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("OidcSubject claim not found in current user identity.");

    public bool IsOrgAdmin
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue("isOrgAdmin");
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
