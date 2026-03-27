using FluentAssertions;
using Heimdall.Application.Commands.Admin;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;
using NSubstitute;

namespace Heimdall.Application.Tests.Commands;

public class AdminDeleteVaultCommandHandlerTests
{
    private readonly IVaultRepository _vaultRepo = Substitute.For<IVaultRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuditLogRepository _auditRepo = Substitute.For<IAuditLogRepository>();

    private AdminDeleteVaultCommandHandler CreateHandler() =>
        new(_vaultRepo, _userRepo, _auditRepo);

    private static User MakeAdmin(Guid orgId)
    {
        var u = new User(orgId, "admin@example.com", "Admin", "sub|admin");
        typeof(User).GetProperty(nameof(User.IsOrgAdmin))!.SetValue(u, true, null);
        return u;
    }

    [Fact]
    public async Task Handle_AdminDeletesVaultInSameOrg_SoftDeletesVault()
    {
        var orgId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var admin = MakeAdmin(orgId);
        var vault = new Vault(orgId, "Vault To Delete", adminId);

        _userRepo.GetByIdAsync(adminId, Arg.Any<CancellationToken>()).Returns(admin);
        _vaultRepo.GetByIdAsync(vaultId, Arg.Any<CancellationToken>()).Returns(vault);
        _auditRepo.GetLastSequenceNumberAsync(Arg.Any<CancellationToken>()).Returns(0L);

        var command = new AdminDeleteVaultCommand(adminId, orgId, vaultId);
        await CreateHandler().Handle(command);

        vault.IsDeleted.Should().BeTrue();
        await _vaultRepo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NonAdminCallsAdminDelete_ThrowsForbiddenException()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var vaultId = Guid.NewGuid();

        var user = new User(orgId, "user@example.com", "User", "sub|user"); // not admin

        _userRepo.GetByIdAsync(userId, Arg.Any<CancellationToken>()).Returns(user);

        var command = new AdminDeleteVaultCommand(userId, orgId, vaultId);
        var act = async () => await CreateHandler().Handle(command);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
