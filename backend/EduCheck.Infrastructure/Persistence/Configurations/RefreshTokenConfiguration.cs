using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(t => t.Id);
        // SHA-256 xesh, hex ko'rinishida 64 belgi.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.Property(t => t.ReplacedByTokenHash).HasMaxLength(64);
        builder.Property(t => t.CreatedByIp).HasMaxLength(45);
        builder.Property(t => t.RevokedByIp).HasMaxLength(45);
        builder.Property(t => t.RevokedReason).HasMaxLength(100);
        builder.HasIndex(t => new { t.UserId, t.ExpiresAtUtc });

        builder.HasOne(t => t.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(t => t.IsRevoked);

        // PostgreSQL'ning tizim ustuni xmin parallellik belgisi sifatida: bitta token bilan
        // bir vaqtda kelgan ikki "refresh" so'rovidan faqat bittasi muvaffaqiyatli bo'ladi.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
