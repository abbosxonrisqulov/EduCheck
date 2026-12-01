using EduCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class AssignmentGroupConfiguration : IEntityTypeConfiguration<AssignmentGroup>
{
    public void Configure(EntityTypeBuilder<AssignmentGroup> builder)
    {
        builder.ToTable("assignment_groups");
        builder.HasKey(ag => ag.Id);
        builder.HasIndex(ag => new { ag.AssignmentId, ag.GroupId }).IsUnique();

        builder.HasOne(ag => ag.Assignment)
            .WithMany(a => a.AssignmentGroups)
            .HasForeignKey(ag => ag.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ag => ag.Group)
            .WithMany(g => g.AssignmentGroups)
            .HasForeignKey(ag => ag.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
