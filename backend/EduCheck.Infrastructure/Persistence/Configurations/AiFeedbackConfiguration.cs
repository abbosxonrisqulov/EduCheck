using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class AiFeedbackConfiguration : IEntityTypeConfiguration<AiFeedback>
{
    public void Configure(EntityTypeBuilder<AiFeedback> builder)
    {
        builder.ToTable("ai_feedback");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Provider).HasMaxLength(50).IsRequired();
        builder.Property(f => f.Model).HasMaxLength(100).IsRequired();
        builder.Property(f => f.Language).HasMaxLength(5).IsRequired();
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(32)
            .HasDefaultValue(AiFeedbackStatus.Ready).HasSentinel((AiFeedbackStatus)0);
        builder.Property(f => f.ErrorMessage).HasMaxLength(2000);
        builder.HasIndex(f => f.SubmissionId);
        builder.HasIndex(f => f.Status);
        builder.HasIndex(f => new { f.RequestedById, f.CreatedAtUtc });

        builder.HasOne(f => f.Submission)
            .WithMany(s => s.AiFeedbacks)
            .HasForeignKey(f => f.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
