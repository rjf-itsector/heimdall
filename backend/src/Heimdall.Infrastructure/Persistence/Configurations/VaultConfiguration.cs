using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class VaultConfiguration : IEntityTypeConfiguration<Vault>
{
    public void Configure(EntityTypeBuilder<Vault> entity)
    {
        entity.ToTable("vaults");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.OrganisationId).HasColumnName("organisation_id");

        entity.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Description).HasColumnName("description");
        entity.Property(x => x.CreatedBy).HasColumnName("created_by");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        entity.Property(x => x.DeletedAt).HasColumnName("deleted_at");

        entity.HasIndex(x => new { x.OrganisationId, x.Name })
            .HasDatabaseName("ix_vaults_org_name");

        entity.HasQueryFilter(x => x.DeletedAt == null);

        entity.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId);
    }
}
