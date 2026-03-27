using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Entities;

public class ServiceAccount
{
    public Guid Id { get; private set; }
    public Guid VaultId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public ServiceAccountType Type { get; private set; }
    public VaultRole Role { get; private set; }
    public string ClientId { get; private set; } = default!;
    public string? HashedSecret { get; private set; }
    public string? PublicKeyPem { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Vault? Vault { get; private set; }

    protected ServiceAccount() { }

    public ServiceAccount(
        Guid vaultId,
        string name,
        ServiceAccountType type,
        string clientId,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("ClientId cannot be empty.", nameof(clientId));

        Id = Guid.NewGuid();
        VaultId = vaultId;
        Name = name;
        Description = description;
        Type = type;
        Role = type == ServiceAccountType.ReadOnly ? VaultRole.Reader : VaultRole.Manager;
        ClientId = clientId;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public void SetHashedSecret(string hashedSecret)
    {
        if (string.IsNullOrWhiteSpace(hashedSecret))
            throw new ArgumentException("Hashed secret cannot be empty.", nameof(hashedSecret));
        HashedSecret = hashedSecret;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("Service account is already inactive.");
        IsActive = false;
    }
}
