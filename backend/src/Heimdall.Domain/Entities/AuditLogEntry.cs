using Heimdall.Domain.Enums;

namespace Heimdall.Domain.Entities;

public class AuditLogEntry
{
    public long Id { get; private set; }
    public long SequenceNumber { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid? VaultId { get; private set; }
    public Guid ActorId { get; private set; }
    public ActorType ActorType { get; private set; }
    public string Action { get; private set; } = default!;
    public Guid? ResourceId { get; private set; }
    public string? ResourceType { get; private set; }
    public string? DetailJson { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public string? PreviousHmac { get; private set; }
    public string EntryHmac { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }

    protected AuditLogEntry() { }

    public AuditLogEntry(
        long sequenceNumber,
        Guid organisationId,
        Guid actorId,
        ActorType actorType,
        string action,
        string entryHmac,
        Guid? vaultId = null,
        Guid? resourceId = null,
        string? resourceType = null,
        string? detailJson = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? previousHmac = null,
        DateTime? createdAt = null)
    {
        SequenceNumber = sequenceNumber;
        OrganisationId = organisationId;
        ActorId = actorId;
        ActorType = actorType;
        Action = action;
        EntryHmac = entryHmac;
        VaultId = vaultId;
        ResourceId = resourceId;
        ResourceType = resourceType;
        DetailJson = detailJson;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        PreviousHmac = previousHmac;
        CreatedAt = createdAt ?? DateTime.UtcNow;
    }
}
