using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken");

        builder.HasKey(rt => rt.Id);
        builder.Property(rt => rt.Id).UseIdentityColumn();

        builder.Property(rt => rt.Token).IsRequired().HasMaxLength(500);
        builder.Property(rt => rt.ExpiresOn).IsRequired().HasColumnType("datetime");
        builder.Property(rt => rt.CreatedOn).IsRequired().HasColumnType("datetime");
        builder.Property(rt => rt.RevokedOn).HasColumnType("datetime");

        builder.HasIndex(rt => rt.Token).IsUnique();
    }
}
