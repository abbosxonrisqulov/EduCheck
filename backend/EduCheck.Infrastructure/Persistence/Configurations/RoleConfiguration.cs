using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduCheck.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Name).HasMaxLength(32).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(256);
        builder.HasIndex(r => r.Name).IsUnique();

        // Rollar migratsiya orqali bazaga yoziladi (seed).
        builder.HasData(
            new Role { Id = UserRole.Admin, Name = nameof(UserRole.Admin), Description = "Administrator" },
            new Role { Id = UserRole.Teacher, Name = nameof(UserRole.Teacher), Description = "O'qituvchi" },
            new Role { Id = UserRole.Student, Name = nameof(UserRole.Student), Description = "Talaba" });
    }
}
