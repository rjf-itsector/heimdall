using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Admin;

public class UpdateUserStatusCommandHandler(IUserRepository userRepo)
{
    public async Task<UserDto> Handle(UpdateUserStatusCommand command, CancellationToken ct = default)
    {
        var admin = await userRepo.GetByIdAsync(command.RequestingUserId, ct)
            ?? throw new NotFoundException("Requesting user not found.");

        if (!admin.IsOrgAdmin)
            throw new ForbiddenException("Only org admins can update user status.");

        var target = await userRepo.GetByIdAsync(command.TargetUserId, ct)
            ?? throw new NotFoundException("Target user not found.");

        if (target.OrganisationId != command.OrganisationId)
            throw new ForbiddenException("Cannot modify users from another organisation.");

        if (!command.IsActive)
            target.Deactivate();
        else
            target.Reactivate();

        await userRepo.SaveChangesAsync(ct);

        return new UserDto(target.Id, target.Email, target.DisplayName,
            target.IsActive, target.IsOrgAdmin, target.CreatedAt);
    }
}
