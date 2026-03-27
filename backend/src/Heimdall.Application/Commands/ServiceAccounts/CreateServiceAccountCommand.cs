using Heimdall.Domain.Enums;

namespace Heimdall.Application.Commands.ServiceAccounts;

public record CreateServiceAccountCommand(
    Guid VaultId,
    Guid RequestingUserId,
    Guid OrganisationId,
    string Name,
    string? Description,
    ServiceAccountType Type);
