using Heimdall.Domain.Enums;

namespace Heimdall.Api.Models;

public record CreateServiceAccountRequest(
    string Name,
    string? Description,
    ServiceAccountType Type);
