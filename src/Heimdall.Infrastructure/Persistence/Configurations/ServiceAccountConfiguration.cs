using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class ServiceAccountConfiguration : IEntityTypeConfiguration<ServiceAccount>
{
    public void Configure(EntityTypeBuilder<ServiceAccount> entity)
    {
        entity.ToTable("service_accounts");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.VaultId).HasColumnName("vault_id");

        entity.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);

        entity.Property(x => x.ClientId)
            .HasColumnName("client_id")
            .HasMaxLength(100)
            .IsRequired();

        entity.Property(x => x.Type)
            .HasColumnName("type")
            .HasConversion<int>();

        entity.Property(x => x.Role)
            .HasColumnName("role")
            .HasConversion<int>();

        entity.Property(x => x.HashedSecret).HasColumnName("hashed_secret");
        entity.Property(x => x.PublicKeyPem).HasColumnName("public_key_pem");
        entity.Property(x => x.IsActive).HasColumnName("is_active");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.HasIndex(x => x.ClientId)
            .IsUnique()
            .HasDatabaseName("ix_service_accounts_client_id");

        entity.HasOne(x => x.Vault)
            .WithMany()
            .HasForeignKey(x => x.VaultId);
    }
}
