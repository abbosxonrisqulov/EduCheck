using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.ToTable("grades", t =>
        {
            t.HasCheckConstraint("ck_grades_auto_score", "auto_score >= 0 AND auto_score <= max_score");
            t.HasCheckConstraint("ck_grades_tests", "passed_tests >= 0 AND passed_tests <= total_tests");
        });
        builder.HasKey(g => g.Id);
        builder.Property(g => g.AutoScore).HasPrecision(6, 2);
        builder.Property(g => g.MaxScore).HasPrecision(6, 2);
        builder.Property(g => g.OverrideScore).HasPrecision(6, 2);
        builder.Property(g => g.TeacherComment).HasMaxLength(2000);

        // Har bir urinishga bitta baho.
        builder.HasIndex(g => g.SubmissionId).IsUnique();
        builder.HasOne(g => g.Submission)
            .WithOne(s => s.Grade)
            .HasForeignKey<Grade>(g => g.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(g => g.GradedBy)
            .WithMany()
            .HasForeignKey(g => g.GradedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Ignore(g => g.FinalScore);
    }
}
