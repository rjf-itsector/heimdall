using Heimdall.Application.Constants;
using Heimdall.Application.DTOs;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Services;
using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Application.Commands.ServiceAccounts;

public class CreateServiceAccountCommandHandler(
    IVaultMemberRepository memberRepo,
    IServiceAccountRepository serviceAccountRepo,
    IApiKeyService apiKeyService,
    IAuditLogRepository auditRepo)
{
    public async Task<ServiceAccountCreatedDto> Handle(
        CreateServiceAccountCommand command,
        CancellationToken ct = default)
    {
        var member = await memberRepo.GetByVaultAndUserAsync(command.VaultId, command.RequestingUserId, ct)
            ?? throw new ForbiddenException("You are not a member of this vault.");

        if (member.Role == VaultRole.Reader)
            throw new ForbiddenException("Readers cannot create service accounts.");

        var rawApiKey = apiKeyService.GenerateApiKey();
        var hashedKey = apiKeyService.HashApiKey(rawApiKey);

        var clientId = Guid.NewGuid().ToString("N");
        var sa = new ServiceAccount(command.VaultId, command.Name, command.Type, clientId, command.Description);
        sa.SetHashedSecret(hashedKey);

        await serviceAccountRepo.AddAsync(sa, ct);
        await serviceAccountRepo.SaveChangesAsync(ct);

        var seqNo = await auditRepo.GetLastSequenceNumberAsync(ct);
        var auditEntry = new AuditLogEntry(
            seqNo + 1,
            command.OrganisationId,
            command.RequestingUserId,
            ActorType.User,
            AuditEventTypes.ServiceAccountCreated,
            string.Empty,
            vaultId: command.VaultId,
            resourceId: sa.Id,
            resourceType: "ServiceAccount");
        await auditRepo.AppendAsync(auditEntry, ct);

        return new ServiceAccountCreatedDto(
            sa.Id, sa.VaultId, sa.Name, sa.Description, sa.Type, sa.IsActive, sa.CreatedAt,
            rawApiKey);
    }
}
