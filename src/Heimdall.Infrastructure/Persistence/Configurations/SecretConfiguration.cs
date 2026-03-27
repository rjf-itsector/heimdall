using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class SecretConfiguration : IEntityTypeConfiguration<Secret>
{
    public void Configure(EntityTypeBuilder<Secret> entity)
    {
        entity.ToTable("secrets");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.VaultId).HasColumnName("vault_id");

        entity.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Type)
            .HasColumnName("type")
            .HasConversion<int>();

        entity.Property(x => x.CreatedBy).HasColumnName("created_by");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        entity.Property(x => x.DeletedAt).HasColumnName("deleted_at");

        entity.HasIndex(x => new { x.VaultId, x.Name })
            .HasDatabaseName("ix_secrets_vault_name");

        entity.HasQueryFilter(x => x.DeletedAt == null);

        entity.HasOne(x => x.Vault)
            .WithMany(v => v.Secrets)
            .HasForeignKey(x => x.VaultId);
    }
}
