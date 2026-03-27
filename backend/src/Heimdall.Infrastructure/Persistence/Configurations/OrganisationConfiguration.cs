using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class OrganisationConfiguration : IEntityTypeConfiguration<Organisation>
{
    public void Configure(EntityTypeBuilder<Organisation> entity)
    {
        entity.ToTable("organisations");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        entity.Property(x => x.SettingsJson).HasColumnName("settings_json");

        entity.HasIndex(x => x.Name).HasDatabaseName("ix_organisations_name");
    }
}
