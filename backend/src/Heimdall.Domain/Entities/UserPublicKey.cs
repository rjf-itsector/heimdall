using Heimdall.Domain.Exceptions;

namespace Heimdall.Domain.Entities;

public class UserPublicKey
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string KeyPem { get; private set; } = default!;
    public string Algorithm { get; private set; } = default!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public User? User { get; private set; }

    protected UserPublicKey() { }

    public UserPublicKey(Guid userId, string keyPem, string algorithm)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        KeyPem = keyPem;
        Algorithm = algorithm;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("Key is already inactive.");
        IsActive = false;
    }
}
