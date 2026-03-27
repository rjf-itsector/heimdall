namespace Heimdall.Domain.Entities;

public class VaultServerKey
{
    public Guid Id { get; private set; }
    public Guid VaultId { get; private set; }
    public string ServerWrappedVekBase64 { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }

    public Vault? Vault { get; private set; }

    protected VaultServerKey() { }

    public VaultServerKey(Guid vaultId, string serverWrappedVekBase64)
    {
        Id = Guid.NewGuid();
        VaultId = vaultId;
        ServerWrappedVekBase64 = serverWrappedVekBase64;
        CreatedAt = DateTime.UtcNow;
    }
}
