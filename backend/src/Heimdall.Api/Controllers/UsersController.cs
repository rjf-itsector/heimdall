using Heimdall.Application.Interfaces;
using Heimdall.Application.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Heimdall.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(
    ICurrentUserService currentUser,
    SearchUsersQueryHandler searchHandler) : ControllerBase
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

    [HttpGet("search")]
    public async Task<IActionResult> SearchUsers([FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Ok(Array.Empty<object>());

        var query = new SearchUsersQuery(currentUser.OrganisationId, q.Trim());
        var results = await searchHandler.Handle(query, ct);
        return Ok(results);
    }
}
