using Heimdall.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("me")]
    public IActionResult GetMe()
    {
        return Ok(new
        {
            id = currentUser.UserId,
            organisationId = currentUser.OrganisationId,
            isOrgAdmin = currentUser.IsOrgAdmin,
        });
    }
}
