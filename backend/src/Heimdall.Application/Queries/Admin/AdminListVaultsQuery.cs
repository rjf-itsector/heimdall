namespace Heimdall.Application.Queries.Admin;

public record AdminListVaultsQuery(
    Guid RequestingUserId,
    Guid OrganisationId);
