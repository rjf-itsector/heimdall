using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.Users;

public class ProvisionUserCommandHandler
{
    private readonly IUserRepository _userRepo;

    public ProvisionUserCommandHandler(IUserRepository userRepo, IOrganisationRepository orgRepo)
    {
        ArgumentNullException.ThrowIfNull(userRepo);
        ArgumentNullException.ThrowIfNull(orgRepo);
        _userRepo = userRepo;
    }

    public async Task<User> Handle(ProvisionUserCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email))
            throw new InvalidClaimException("Email claim is required.");

        var existing = await _userRepo.GetByOidcSubjectAsync(command.OrgId, command.OidcSubject, ct);

        if (existing is not null)
        {
            existing.Update(command.Email, command.DisplayName);
            await _userRepo.SaveChangesAsync(ct);
            return existing;
        }

        var user = new User(command.OrgId, command.Email, command.DisplayName, command.OidcSubject);
        await _userRepo.AddAsync(user, ct);
        await _userRepo.SaveChangesAsync(ct);
        return user;
    }
}
