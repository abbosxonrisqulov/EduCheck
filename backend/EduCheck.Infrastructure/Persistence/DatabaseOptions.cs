namespace EduCheck.Infrastructure.Persistence;

/// <summary>appsettings dagi "Database" bo'limi.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// true bo'lsa, ilova ishga tushganda kutilayotgan migratsiyalar avtomatik qo'llanadi.
    /// Faqat Development uchun yoqiladi; production'da migratsiya alohida bosqichda bajariladi.
    /// </summary>
    public bool ApplyMigrationsOnStartup { get; set; }
}
