using EduCheck.Domain.Entities;

namespace EduCheck.Application.Interfaces.Persistence;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListAsync(int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    void Add(User user);
}

public interface IRefreshTokenRepository
{
    /// <summary>Token xeshi bo'yicha qidiradi (foydalanuvchi bilan birga).</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveForUserAsync(Guid userId, DateTime nowUtc, CancellationToken ct = default);
    void Add(RefreshToken token);
}

public interface IActivityLogRepository
{
    void Add(ActivityLog log);
}

/// <summary>Bir nechta repozitoriydagi o'zgarishlarni bitta tranzaksiyada saqlaydi.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
