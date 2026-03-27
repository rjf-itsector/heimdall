using Heimdall.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Heimdall.Infrastructure.Persistence.Configurations;

public class UserPublicKeyConfiguration : IEntityTypeConfiguration<UserPublicKey>
{
    public void Configure(EntityTypeBuilder<UserPublicKey> entity)
    {
        entity.ToTable("user_public_keys");

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");

        entity.Property(x => x.UserId).HasColumnName("user_id");

        entity.Property(x => x.KeyPem)
            .HasColumnName("key_pem")
            .IsRequired()
            .HasColumnType("text");

        entity.Property(x => x.Algorithm)
            .HasColumnName("algorithm")
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(x => x.IsActive).HasColumnName("is_active");
        entity.Property(x => x.CreatedAt).HasColumnName("created_at");

        entity.HasOne(x => x.User)
            .WithMany(u => u.PublicKeys)
            .HasForeignKey(x => x.UserId);
    }
}
