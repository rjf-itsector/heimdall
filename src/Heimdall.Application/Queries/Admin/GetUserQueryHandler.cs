using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Queries.Admin;

public class GetUserQueryHandler(IUserRepository userRepo)
{
    public async Task<UserDto> Handle(GetUserQuery query, CancellationToken ct = default)
    {
        var admin = await userRepo.GetByIdAsync(query.RequestingUserId, ct)
            ?? throw new NotFoundException("Requesting user not found.");

        if (!admin.IsOrgAdmin)
            throw new ForbiddenException("Only org admins can view user details.");

        var target = await userRepo.GetByIdAsync(query.TargetUserId, ct)
            ?? throw new NotFoundException("User not found.");

        if (target.OrganisationId != query.OrganisationId)
            throw new ForbiddenException("User does not belong to your organisation.");

        return new UserDto(target.Id, target.Email, target.DisplayName,
            target.IsActive, target.IsOrgAdmin, target.CreatedAt);
    }
}
