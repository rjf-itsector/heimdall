using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries.Admin;

public class ListUsersQueryHandler(IUserRepository userRepo)
{
    public async Task<PagedResult<UserDto>> Handle(ListUsersQuery query, CancellationToken ct = default)
    {
        var admin = await userRepo.GetByIdAsync(query.RequestingUserId, ct)
            ?? throw new NotFoundException("Requesting user not found.");

        if (!admin.IsOrgAdmin)
            throw new ForbiddenException("Only org admins can list users.");

        var take = Math.Min(query.Take, 100);

        var (items, total) = await userRepo.ListByOrganisationIdAsync(
            query.OrganisationId, query.IsActive, query.Skip, take, ct);

        var dtos = items.Select(u =>
            new UserDto(u.Id, u.Email, u.DisplayName, u.IsActive, u.IsOrgAdmin, u.CreatedAt))
            .ToList();

        return new PagedResult<UserDto>(dtos, total, query.Skip, take);
    }
}
