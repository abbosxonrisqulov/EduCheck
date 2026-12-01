using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class ExecutionJobConfiguration : IEntityTypeConfiguration<ExecutionJob>
{
    public void Configure(EntityTypeBuilder<ExecutionJob> builder)
    {
        builder.ToTable("execution_jobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(j => j.ExternalToken).HasMaxLength(128);
        builder.Property(j => j.ErrorMessage).HasMaxLength(4000);
        builder.HasIndex(j => j.Status);
        builder.HasIndex(j => j.ExternalToken);

        builder.HasOne(j => j.Submission)
            .WithMany(s => s.ExecutionJobs)
            .HasForeignKey(j => j.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
