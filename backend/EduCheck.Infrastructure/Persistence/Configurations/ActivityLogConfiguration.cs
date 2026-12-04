using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("activity_logs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Action).HasMaxLength(100).IsRequired();
        builder.Property(l => l.EntityName).HasMaxLength(100);
        builder.Property(l => l.Details).HasColumnType("jsonb");
        builder.Property(l => l.IpAddress).HasMaxLength(45);
        builder.Property(l => l.UserAgent).HasMaxLength(512);
        builder.HasIndex(l => new { l.UserId, l.CreatedAtUtc });
        builder.HasIndex(l => new { l.EntityName, l.EntityId });
        builder.HasIndex(l => new { l.Action, l.CreatedAtUtc });
        builder.HasIndex(l => l.CreatedAtUtc);

        // Foydalanuvchi o'chirilsa ham audit yozuvi qoladi.
        builder.HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
