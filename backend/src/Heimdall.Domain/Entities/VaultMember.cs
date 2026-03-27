using Heimdall.Domain.Enums;

namespace Heimdall.Domain.Entities;

public class VaultMember
{
    public Guid Id { get; private set; }
    public Guid VaultId { get; private set; }
    public Guid UserId { get; private set; }
    public VaultRole Role { get; private set; }
    public string WrappedVekBase64 { get; private set; } = default!;
    public Guid AddedBy { get; private set; }
    public DateTime AddedAt { get; private set; }

    public Vault? Vault { get; private set; }
    public User? User { get; private set; }

    protected VaultMember() { }

    public VaultMember(Guid vaultId, Guid userId, VaultRole role, string wrappedVekBase64, Guid addedBy)
    {
        Id = Guid.NewGuid();
        VaultId = vaultId;
        UserId = userId;
        Role = role;
        WrappedVekBase64 = wrappedVekBase64;
        AddedBy = addedBy;
        AddedAt = DateTime.UtcNow;
    }

    public void UpdateRole(VaultRole newRole)
    {
        Role = newRole;
    }

    public void UpdateWrappedVek(string newWrappedVekBase64)
    {
        if (string.IsNullOrWhiteSpace(newWrappedVekBase64))
            throw new ArgumentException("Wrapped VEK cannot be empty.", nameof(newWrappedVekBase64));
        WrappedVekBase64 = newWrappedVekBase64;
    }
}
