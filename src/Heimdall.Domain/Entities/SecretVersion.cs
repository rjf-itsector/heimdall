namespace Heimdall.Domain.Entities;

public class SecretVersion
{
    public Guid Id { get; private set; }
    public Guid SecretId { get; private set; }
    public int VersionNumber { get; private set; }
    public string CiphertextBase64 { get; private set; } = default!;
    public string IvBase64 { get; private set; } = default!;
    public string TagBase64 { get; private set; } = default!;
    public string? MetadataJson { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Secret? Secret { get; private set; }

    protected SecretVersion() { }

    public SecretVersion(
        Guid secretId,
        int versionNumber,
        string ciphertextBase64,
        string ivBase64,
        string tagBase64,
        Guid createdBy,
        string? metadataJson = null)
    {
        Id = Guid.NewGuid();
        SecretId = secretId;
        VersionNumber = versionNumber;
        CiphertextBase64 = ciphertextBase64;
        IvBase64 = ivBase64;
        TagBase64 = tagBase64;
        CreatedBy = createdBy;
        MetadataJson = metadataJson;
        CreatedAt = DateTime.UtcNow;
    }
}
