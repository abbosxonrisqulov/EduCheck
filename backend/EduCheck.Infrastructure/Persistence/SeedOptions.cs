namespace EduCheck.Infrastructure.Persistence;

/// <summary>
/// appsettings dagi "Seed" bo'limi. Ikkala qiymat ham berilgan bo'lsagina boshlang'ich administrator yaratiladi.
/// AdminPassword repozitoriyga yozilmaydi: Development'da user-secrets orqali beriladi.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public string AdminFirstName { get; set; } = "System";
    public string AdminLastName { get; set; } = "Admin";

    /// <summary>
    /// true bo'lsa (faqat Development) demo fan, 3 guruh, 45 talaba va topshiriq yaratiladi.
    /// Bir martalik: dotnet run --project EduCheck.API -- --Seed:Demo=true
    /// </summary>
    public bool Demo { get; set; }

    /// <summary>Demo guruhlar biriktiriladigan mavjud o'qituvchi emaili. Bo'sh yoki topilmasa demo o'qituvchi yaratiladi.</summary>
    public string? DemoTeacherEmail { get; set; }
}
