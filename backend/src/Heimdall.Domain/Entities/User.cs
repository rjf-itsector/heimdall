using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Email { get; private set; } = default!;
    public string DisplayName { get; private set; } = default!;
    public string OidcSubject { get; private set; } = default!;
    public bool IsActive { get; private set; }
    public bool IsOrgAdmin { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Organisation? Organisation { get; private set; }
    public ICollection<UserPublicKey> PublicKeys { get; private set; } = new List<UserPublicKey>();

    protected User() { }

    public User(Guid organisationId, string email, string displayName, string oidcSubject)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty.", nameof(email));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("DisplayName cannot be empty.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(oidcSubject))
            throw new ArgumentException("OidcSubject cannot be empty.", nameof(oidcSubject));

        Id = Guid.NewGuid();
        OrganisationId = organisationId;
        Email = email;
        DisplayName = displayName;
        OidcSubject = oidcSubject;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("User is already inactive.");
        IsActive = false;
    }

    public void Reactivate()
    {
        if (IsActive)
            throw new DomainException("User is already active.");
        IsActive = true;
    }

    public void Update(string email, string displayName)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty.", nameof(email));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("DisplayName cannot be empty.", nameof(displayName));
        Email = email;
        DisplayName = displayName;
    }

    public void SetOrgAdmin(bool isOrgAdmin) => IsOrgAdmin = isOrgAdmin;

    public void UpdateOidcSubject(string oidcSubject)
    {
        if (string.IsNullOrWhiteSpace(oidcSubject))
            throw new ArgumentException("OidcSubject cannot be empty.", nameof(oidcSubject));
        OidcSubject = oidcSubject;
    }
}
