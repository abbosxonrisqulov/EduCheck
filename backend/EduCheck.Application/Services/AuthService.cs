using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Interfaces.Auth;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default);
    Task LogoutAsync(Guid userId, string refreshToken, string? ip, CancellationToken ct = default);
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    Task<UserDto> UpdateLanguageAsync(Guid userId, string language, CancellationToken ct = default);
}

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider time) : IAuthService
{
    private const string InvalidCredentials = "Email yoki parol noto'g'ri.";
    private const string InvalidRefreshToken = "Refresh token yaroqsiz yoki muddati tugagan.";

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public async Task<UserDto> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (await users.ExistsByNormalizedEmailAsync(normalizedEmail, ct))
        {
            throw new ConflictException("Bu email bilan foydalanuvchi allaqachon ro'yxatdan o'tgan.");
        }

        // O'zi ro'yxatdan o'tgan foydalanuvchi har doim talaba. O'qituvchi va adminni faqat administrator yaratadi.
        var user = new User
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = passwordHasher.Hash(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            RoleId = UserRole.Student
        };

        users.Add(user);
        Log("auth.register", user.Id, ip);
        await unitOfWork.SaveChangesAsync(ct);

        return UserDto.FromEntity(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var user = await users.GetByNormalizedEmailAsync(NormalizeEmail(request.Email), ct);

        if (user is null)
        {
            // Javob vaqti orqali email mavjudligini aniqlab bo'lmasligi uchun baribir xesh hisoblanadi.
            passwordHasher.Hash(request.Password);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (user.IsLockedOut(now))
        {
            throw new AuthenticationFailedException(
                "Juda ko'p noto'g'ri urinish. Hisob vaqtincha bloklangan, birozdan keyin qayta urinib ko'ring.");
        }

        if (!passwordHasher.Verify(user.PasswordHash, request.Password, out var needsRehash))
        {
            user.RegisterFailedLogin(now);
            Log("auth.login_failed", user.Id, ip);
            await unitOfWork.SaveChangesAsync(ct);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (!user.IsActive)
        {
            throw new AuthenticationFailedException("Hisob faol emas. Administratorga murojaat qiling.");
        }

        if (needsRehash)
        {
            user.PasswordHash = passwordHasher.Hash(request.Password);
        }

        user.RegisterSuccessfulLogin(now);
        var response = IssueTokens(user, now, ip);
        Log("auth.login", user.Id, ip);
        await unitOfWork.SaveChangesAsync(ct);

        return response;
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var existing = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(refreshToken), ct)
            ?? throw new AuthenticationFailedException(InvalidRefreshToken);

        if (existing.IsRevoked)
        {
            // Bekor qilingan token qayta ishlatildi: token o'g'irlangan bo'lishi mumkin.
            // Xavfsizlik uchun foydalanuvchining barcha faol refresh tokenlari bekor qilinadi.
            foreach (var active in await refreshTokens.GetActiveForUserAsync(existing.UserId, now, ct))
            {
                active.Revoke(now, "Reuse detected", ip);
            }

            Log("auth.refresh_reuse_detected", existing.UserId, ip);
            await SaveIgnoringConcurrencyAsync(ct);
            throw new AuthenticationFailedException(InvalidRefreshToken);
        }

        var user = existing.User;
        if (existing.IsExpired(now) || user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException(InvalidRefreshToken);
        }

        // Rotation: eski token bekor qilinadi, o'rniga yangisi beriladi.
        var response = IssueTokens(user, now, ip, replaced: existing);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            // Xuddi shu token bilan parallel so'rov allaqachon yangilab bo'lgan.
            throw new AuthenticationFailedException(InvalidRefreshToken);
        }

        return response;
    }

    public async Task LogoutAsync(Guid userId, string refreshToken, string? ip, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(refreshToken), ct);

        // Boshqa foydalanuvchining tokeni bo'lsa ham, mavjud emasligi kabi javob beramiz (ma'lumot sizdirmaslik uchun).
        if (token is not null && token.UserId == userId)
        {
            token.Revoke(now, "Logout", ip);
        }

        Log("auth.logout", userId, ip);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Foydalanuvchi topilmadi.");
        return UserDto.FromEntity(user);
    }

    public async Task<UserDto> UpdateLanguageAsync(Guid userId, string language, CancellationToken ct = default)
    {
        if (!User.SupportedLanguages.Contains(language))
        {
            throw new ValidationFailedException("Til uz, ru yoki en bo'lishi kerak.");
        }

        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("Foydalanuvchi topilmadi.");
        user.PreferredLanguage = language;
        await unitOfWork.SaveChangesAsync(ct);
        return UserDto.FromEntity(user);
    }

    private async Task SaveIgnoringConcurrencyAsync(CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            // Parallel so'rov tokenlarni allaqachon o'zgartirgan; natija baribir 401.
        }
    }

    private AuthResponse IssueTokens(User user, DateTime now, string? ip, RefreshToken? replaced = null)
    {
        var access = tokenService.CreateAccessToken(user);
        var rawRefresh = tokenService.GenerateRefreshToken();
        var refreshHash = tokenService.HashRefreshToken(rawRefresh);

        var refresh = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = now.Add(tokenService.RefreshTokenLifetime),
            CreatedByIp = ip
        };
        refreshTokens.Add(refresh);
        replaced?.Revoke(now, "Rotated", ip, refreshHash);

        return new AuthResponse(access.Token, access.ExpiresAtUtc, rawRefresh, refresh.ExpiresAtUtc, "Bearer",
            UserDto.FromEntity(user));
    }

    private void Log(string action, Guid? userId, string? ip) =>
        activityLogs.Add(new ActivityLog
        {
            Action = action,
            UserId = userId,
            EntityName = nameof(User),
            EntityId = userId,
            IpAddress = ip
        });
}
