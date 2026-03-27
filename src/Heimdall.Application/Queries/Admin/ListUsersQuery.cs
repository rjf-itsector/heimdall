namespace Heimdall.Application.Queries.Admin;

public record ListUsersQuery(
    Guid RequestingUserId,
    Guid OrganisationId,
    bool? IsActive = null,
    int Skip = 0,
    int Take = 50);
