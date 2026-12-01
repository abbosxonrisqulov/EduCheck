using EduCheck.Domain.Entities;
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
        builder.Property(f => f.Explanation).IsRequired();
        builder.HasIndex(f => f.SubmissionId);

        builder.HasOne(f => f.Submission)
            .WithMany(s => s.AiFeedbacks)
            .HasForeignKey(f => f.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
