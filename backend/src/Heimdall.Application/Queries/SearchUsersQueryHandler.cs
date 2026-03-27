using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;

namespace Heimdall.Application.Queries;

public class SearchUsersQueryHandler(IUserRepository userRepo)
{
    public async Task<List<UserDto>> Handle(SearchUsersQuery query, CancellationToken ct = default)
    {
        var users = await userRepo.SearchByNameAsync(query.OrganisationId, query.Query, 10, ct);
        return users.Select(u => new UserDto(u.Id, u.Email, u.DisplayName, u.IsActive, u.IsOrgAdmin, u.CreatedAt)).ToList();
    }
}
