using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("submissions", t => t.HasCheckConstraint("ck_submissions_attempt", "attempt_number > 0"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.SourceCode).IsRequired();
        builder.Property(s => s.Language).HasConversion<string>().HasMaxLength(32);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(s => new { s.AssignmentId, s.StudentId, s.AttemptNumber }).IsUnique();
        builder.HasIndex(s => new { s.StudentId, s.SubmittedAtUtc });
        builder.HasIndex(s => s.Status);

        builder.HasOne(s => s.Assignment)
            .WithMany(a => a.Submissions)
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Talaba o'chirilsa ham urinishlar audit uchun saqlanishi kerak, shuning uchun Restrict.
        builder.HasOne(s => s.Student)
            .WithMany(u => u.Submissions)
            .HasForeignKey(s => s.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(s => s.OwnerId);
    }
}
