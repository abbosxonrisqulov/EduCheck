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

    public async Task<IReadOnlyList<User>> ListAsync(int skip, int take, CancellationToken ct = default) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id)
            .Skip(skip).Take(take)
            .ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct = default) => db.Users.CountAsync(ct);

    public void Add(User user) => db.Users.Add(user);
}
