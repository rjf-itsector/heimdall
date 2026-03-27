namespace Heimdall.Application.Commands.Admin;

public record UpdateUserStatusCommand(
    Guid RequestingUserId,
    Guid OrganisationId,
    Guid TargetUserId,
    bool IsActive);
