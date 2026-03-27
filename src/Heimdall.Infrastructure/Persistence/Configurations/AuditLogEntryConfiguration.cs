using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> entity)
    {
        entity.ToTable("audit_log");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        entity.Property(x => x.SequenceNumber).HasColumnName("sequence_number");
        entity.Property(x => x.OrganisationId).HasColumnName("organisation_id");
        entity.Property(x => x.VaultId).HasColumnName("vault_id");
        entity.Property(x => x.ActorId).HasColumnName("actor_id").IsRequired();

        entity.Property(x => x.ActorType)
            .HasColumnName("actor_type")
            .HasConversion<int>();

        entity.Property(x => x.Action)
            .HasColumnName("action")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(x => x.ResourceId).HasColumnName("resource_id");

        entity.Property(x => x.ResourceType)
            .HasColumnName("resource_type")
            .HasMaxLength(100);

        entity.Property(x => x.DetailJson).HasColumnName("detail_json");

        entity.Property(x => x.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45);

        entity.Property(x => x.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(500);

        entity.Property(x => x.PreviousHmac).HasColumnName("previous_hmac");
        entity.Property(x => x.EntryHmac).HasColumnName("entry_hmac").IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.HasIndex(x => x.SequenceNumber)
            .IsUnique()
            .HasDatabaseName("ix_audit_log_sequence_number");

        entity.HasIndex(x => new { x.OrganisationId, x.CreatedAt })
            .HasDatabaseName("ix_audit_log_org_created_at");

        entity.HasIndex(x => x.VaultId)
            .HasDatabaseName("ix_audit_log_vault_id");

        // Enforce insert-only: all properties except Id cannot be modified after insert
        foreach (var property in entity.Metadata.GetProperties())
        {
            if (property.Name != "Id")
                property.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        }
    }
}
