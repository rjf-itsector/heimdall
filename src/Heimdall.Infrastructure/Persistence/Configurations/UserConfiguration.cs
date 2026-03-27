using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("users");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.OrganisationId).HasColumnName("organisation_id");

        entity.Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.OidcSubject)
            .HasColumnName("oidc_subject")
            .HasMaxLength(500)
            .IsRequired();

        entity.Property(x => x.IsActive).HasColumnName("is_active");
        entity.Property(x => x.IsOrgAdmin).HasColumnName("is_org_admin");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.HasIndex(x => new { x.OrganisationId, x.OidcSubject })
            .IsUnique()
            .HasDatabaseName("ix_users_org_oidc_subject");

        entity.HasIndex(x => x.Email).HasDatabaseName("ix_users_email");

        entity.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId);
    }
}
