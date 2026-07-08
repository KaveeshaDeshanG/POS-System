using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Token).IsRequired().HasMaxLength(512);
        builder.HasIndex(r => r.Token).IsUnique();
        builder.Property(r => r.UserId).IsRequired().HasMaxLength(450);
        builder.HasIndex(r => r.UserId);
        builder.Property(r => r.FamilyId).IsRequired().HasMaxLength(100);
        builder.HasIndex(r => r.FamilyId);
        builder.Property(r => r.CreatedByIp).HasMaxLength(45);
        builder.Property(r => r.RevokedByIp).HasMaxLength(45);
        builder.Property(r => r.DeviceInfo).HasMaxLength(500);
        builder.Property(r => r.ReplacedByToken).HasMaxLength(512);
        builder.Property(r => r.RevokeReason).HasMaxLength(200);
        builder.Ignore(r => r.IsExpired);
        builder.Ignore(r => r.IsRevoked);
        builder.Ignore(r => r.IsActive);
    }
}
