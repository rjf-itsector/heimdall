using Heimdall.Domain.Enums;

namespace Heimdall.Api.Models;

public record ChangeMemberRoleRequest(VaultRole NewRole);
