using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class ExecutionResultConfiguration : IEntityTypeConfiguration<ExecutionResult>
{
    public void Configure(EntityTypeBuilder<ExecutionResult> builder)
    {
        builder.ToTable("execution_results");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(r => new { r.ExecutionJobId, r.TestCaseId }).IsUnique();

        builder.HasOne(r => r.ExecutionJob)
            .WithMany(j => j.Results)
            .HasForeignKey(r => r.ExecutionJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.TestCase)
            .WithMany(tc => tc.Results)
            .HasForeignKey(r => r.TestCaseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
