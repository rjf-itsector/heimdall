namespace Heimdall.Application.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
    Guid OrganisationId { get; }
    string OidcSubject { get; }
    bool IsOrgAdmin { get; }
}
