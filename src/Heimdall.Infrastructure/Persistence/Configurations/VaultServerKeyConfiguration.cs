using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class VaultServerKeyConfiguration : IEntityTypeConfiguration<VaultServerKey>
{
    public void Configure(EntityTypeBuilder<VaultServerKey> entity)
    {
        entity.ToTable("vault_server_keys");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.VaultId).HasColumnName("vault_id");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.Property(x => x.ServerWrappedVekBase64)
            .HasColumnName("server_wrapped_vek_base64")
            .IsRequired()
            .HasColumnType("text");

        entity.HasIndex(x => x.VaultId)
            .IsUnique()
            .HasDatabaseName("ix_vault_server_keys_vault_id");

        entity.HasOne(x => x.Vault)
            .WithOne()
            .HasForeignKey<VaultServerKey>(x => x.VaultId);
    }
}
