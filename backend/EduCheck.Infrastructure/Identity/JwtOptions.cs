using System.Text;

namespace EduCheck.Infrastructure.Identity;

/// <summary>appsettings dagi "Jwt" bo'limi. SigningKey repozitoriyga yozilmaydi (user-secrets yoki muhit o'zgaruvchisi).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = "EduCheck";
    public string Audience { get; set; } = "EduCheck.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;

    public static string? Validate(JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            return "Jwt:SigningKey sozlanmagan. Development uchun: cd backend/EduCheck.API, so'ng " +
                   "dotnet user-secrets set \"Jwt:SigningKey\" \"<kamida 32 belgili tasodifiy matn>\". " +
                   "Production'da Jwt__SigningKey muhit o'zgaruvchisini bering.";
        }

        if (Encoding.UTF8.GetByteCount(options.SigningKey) < MinimumKeyBytes)
        {
            return $"Jwt:SigningKey juda qisqa: kamida {MinimumKeyBytes} bayt (belgi) bo'lishi kerak.";
        }

        if (options.AccessTokenMinutes is < 1 or > 120)
        {
            return "Jwt:AccessTokenMinutes 1 dan 120 gacha bo'lishi kerak.";
        }

        if (options.RefreshTokenDays is < 1 or > 90)
        {
            return "Jwt:RefreshTokenDays 1 dan 90 gacha bo'lishi kerak.";
        }

        return null;
    }
}

/// <summary>Noto'g'ri sozlamada ilova ishga tushmaydi va aniq sababni ko'rsatadi.</summary>
public sealed class JwtOptionsValidator : Microsoft.Extensions.Options.IValidateOptions<JwtOptions>
{
    public Microsoft.Extensions.Options.ValidateOptionsResult Validate(string? name, JwtOptions options) =>
        JwtOptions.Validate(options) is { } error
            ? Microsoft.Extensions.Options.ValidateOptionsResult.Fail(error)
            : Microsoft.Extensions.Options.ValidateOptionsResult.Success;
}
