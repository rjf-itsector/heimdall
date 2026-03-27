using Heimdall.Domain.Entities;
using Heimdall.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class VaultMemberConfiguration : IEntityTypeConfiguration<VaultMember>
{
    public void Configure(EntityTypeBuilder<VaultMember> entity)
    {
        entity.ToTable("vault_members");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.VaultId).HasColumnName("vault_id");
        entity.Property(x => x.UserId).HasColumnName("user_id");
        entity.Property(x => x.AddedBy).HasColumnName("added_by");
        entity.Property(x => x.AddedAt).HasColumnName("added_at");

        entity.Property(x => x.Role)
            .HasColumnName("role")
            .HasConversion<int>();

        entity.Property(x => x.WrappedVekBase64)
            .HasColumnName("wrapped_vek_base64")
            .IsRequired()
            .HasColumnType("text");

        entity.HasIndex(x => new { x.VaultId, x.UserId })
            .IsUnique()
            .HasDatabaseName("ix_vault_members_vault_user");

        entity.HasOne(x => x.Vault)
            .WithMany(v => v.Members)
            .HasForeignKey(x => x.VaultId);

        entity.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId);
    }
}
