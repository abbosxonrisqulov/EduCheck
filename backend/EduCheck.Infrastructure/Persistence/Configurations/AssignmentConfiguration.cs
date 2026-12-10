using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("assignments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Description).IsRequired();
        builder.Property(a => a.Topic).HasMaxLength(100);
        builder.Property(a => a.Language).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.Difficulty).HasConversion<string>().HasMaxLength(16).HasDefaultValue(AssignmentDifficulty.Medium)
            .HasSentinel((AssignmentDifficulty)0); // qiymat har doim ilovadan yuboriladi; default faqat eski qatorlar uchun
        builder.Property(a => a.MaxScore).HasPrecision(6, 2);
        builder.HasIndex(a => new { a.SubjectId, a.Status });
        builder.HasIndex(a => a.DueAtUtc);

        builder.HasOne(a => a.Subject)
            .WithMany(s => s.Assignments)
            .HasForeignKey(a => a.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.CreatedBy)
            .WithMany()
            .HasForeignKey(a => a.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_assignments_max_score", "max_score > 0");
            t.HasCheckConstraint("ck_assignments_limits", "time_limit_ms > 0 AND memory_limit_kb > 0 AND max_attempts >= 0");
        });

        builder.Ignore(a => a.OwnerId);
    }
}
