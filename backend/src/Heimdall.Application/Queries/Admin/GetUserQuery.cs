namespace Heimdall.Application.Queries.Admin;

public record GetUserQuery(
    Guid RequestingUserId,
    Guid OrganisationId,
    Guid TargetUserId);
