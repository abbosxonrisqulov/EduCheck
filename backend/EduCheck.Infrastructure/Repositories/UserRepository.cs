using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduCheck.Infrastructure.Repositories;

public sealed class UserRepository(ApplicationDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public async Task<IReadOnlyList<User>> ListAsync(UserFilter filter, int skip, int take, CancellationToken ct = default) =>
        await Filter(filter)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id)
            .Skip(skip).Take(take)
            .ToListAsync(ct);

    public Task<int> CountAsync(UserFilter filter, CancellationToken ct = default) => Filter(filter).CountAsync(ct);

    public async Task<IReadOnlyList<User>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToListAsync(ct);

    private IQueryable<User> Filter(UserFilter filter)
    {
        var query = db.Users.AsNoTracking();
        if (filter.Role is { } role)
        {
            query = query.Where(u => u.RoleId == role);
        }

        if (filter.IsActive is { } isActive)
        {
            query = query.Where(u => u.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Email allaqachon NormalizedEmail'da katta harflarda; ism/familiya uchun ToUpper (PostgreSQL'da upper()).
            var term = filter.Search.Trim().ToUpperInvariant();
            query = query.Where(u =>
                u.NormalizedEmail.Contains(term) ||
                u.FirstName.ToUpper().Contains(term) ||
                u.LastName.ToUpper().Contains(term));
        }

        return query;
    }

    public void Add(User user) => db.Users.Add(user);
}
