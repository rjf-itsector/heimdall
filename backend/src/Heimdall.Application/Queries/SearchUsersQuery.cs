namespace Heimdall.Application.Queries;

public record SearchUsersQuery(Guid OrganisationId, string Query);
