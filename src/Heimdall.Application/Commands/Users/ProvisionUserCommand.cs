namespace Heimdall.Application.Commands.Users;

public record ProvisionUserCommand(
    Guid OrgId,
    string OidcSubject,
    string Email,
    string DisplayName);
