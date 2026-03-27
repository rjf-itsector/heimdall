using Heimdall.Domain.Enums;
using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Entities;

public class Secret
{
    public Guid Id { get; private set; }
    public Guid VaultId { get; private set; }
    public string Name { get; private set; } = default!;
    public SecretType Type { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt.HasValue;

    public Vault? Vault { get; private set; }
    public ICollection<SecretVersion> Versions { get; private set; } = new List<SecretVersion>();

    protected Secret() { }

    public Secret(Guid vaultId, string name, SecretType type, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        Id = Guid.NewGuid();
        VaultId = vaultId;
        Name = name;
        Type = type;
        CreatedBy = createdBy;
        CreatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            throw new DomainException("Secret is already deleted.");
        DeletedAt = DateTime.UtcNow;
    }
}
