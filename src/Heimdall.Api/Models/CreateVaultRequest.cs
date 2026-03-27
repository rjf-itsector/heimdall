namespace Heimdall.Api.Models;

public record MemberWvekRequest(Guid UserId, string WrappedVek);

public record CreateVaultRequest(
    string Name,
    string? Description,
    string WrappedVekForServer,
    List<MemberWvekRequest>? MembersWvek);
