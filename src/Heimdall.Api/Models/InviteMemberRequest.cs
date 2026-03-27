using Heimdall.Domain.Enums;

namespace Heimdall.Api.Models;

public record InviteMemberRequest(Guid UserId, VaultRole Role, string WrappedVek);
