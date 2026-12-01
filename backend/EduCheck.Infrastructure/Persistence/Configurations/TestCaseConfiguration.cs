using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class TestCaseConfiguration : IEntityTypeConfiguration<TestCase>
{
    public void Configure(EntityTypeBuilder<TestCase> builder)
    {
        builder.ToTable("test_cases", t => t.HasCheckConstraint("ck_test_cases_weight", "weight > 0"));
        builder.HasKey(tc => tc.Id);
        builder.Property(tc => tc.Input).IsRequired();
        builder.Property(tc => tc.ExpectedOutput).IsRequired();
        builder.Property(tc => tc.Weight).HasPrecision(6, 2);
        builder.HasIndex(tc => new { tc.AssignmentId, tc.OrderIndex });

        builder.HasOne(tc => tc.Assignment)
            .WithMany(a => a.TestCases)
            .HasForeignKey(tc => tc.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
