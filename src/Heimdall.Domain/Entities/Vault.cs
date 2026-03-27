using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Entities;

public class Vault
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt.HasValue;

    public Organisation? Organisation { get; private set; }
    public ICollection<VaultMember> Members { get; private set; } = new List<VaultMember>();
    public ICollection<Secret> Secrets { get; private set; } = new List<Secret>();

    protected Vault() { }

    public Vault(Guid organisationId, string name, Guid createdBy, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        Id = Guid.NewGuid();
        OrganisationId = organisationId;
        Name = name;
        Description = description;
        CreatedBy = createdBy;
        CreatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            throw new DomainException("Vault is already deleted.");
        DeletedAt = DateTime.UtcNow;
    }
}
