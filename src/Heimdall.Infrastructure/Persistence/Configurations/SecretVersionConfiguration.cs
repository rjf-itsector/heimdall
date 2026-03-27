using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class SecretVersionConfiguration : IEntityTypeConfiguration<SecretVersion>
{
    public void Configure(EntityTypeBuilder<SecretVersion> entity)
    {
        entity.ToTable("secret_versions");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.SecretId).HasColumnName("secret_id");
        entity.Property(x => x.VersionNumber).HasColumnName("version_number");

        entity.Property(x => x.CiphertextBase64)
            .HasColumnName("ciphertext_base64")
            .IsRequired()
            .HasColumnType("text");

        entity.Property(x => x.IvBase64)
            .HasColumnName("iv_base64")
            .IsRequired();

        entity.Property(x => x.TagBase64)
            .HasColumnName("tag_base64")
            .IsRequired();

        entity.Property(x => x.MetadataJson).HasColumnName("metadata_json");
        entity.Property(x => x.CreatedBy).HasColumnName("created_by");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.HasIndex(x => new { x.SecretId, x.VersionNumber })
            .HasDatabaseName("ix_secret_versions_secret_version");

        entity.HasOne(x => x.Secret)
            .WithMany(s => s.Versions)
            .HasForeignKey(x => x.SecretId);
    }
}
