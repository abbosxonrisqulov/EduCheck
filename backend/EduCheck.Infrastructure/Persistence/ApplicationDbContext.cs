using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Persistence;

/// <summary>
/// EF Core kontekst. Jadvallar (DbSet) va migratsiyalar 2-haftada qo'shiladi.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Entity konfiguratsiyalari (IEntityTypeConfiguration) 2-haftada qo'shilganda yoqiladi:
        // modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
