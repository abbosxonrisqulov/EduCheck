namespace EduCheck.Application.Ai;

/// <summary>AI tushuntirishlari uchun limitlar ("Ai" bo'limi). Provayder ulanishi Infrastructure'da sozlanadi.</summary>
public sealed class AiFeedbackOptions
{
    public const string SectionName = "Ai";

    /// <summary>Bitta urinish uchun eng ko'p so'rovlar soni.</summary>
    public int MaxRequestsPerSubmission { get; set; } = 3;

    /// <summary>Bitta foydalanuvchining sutkalik so'rovlari limiti (xarajatni nazorat qilish uchun).</summary>
    public int DailyLimitPerUser { get; set; } = 20;

    public int MaxOutputTokens { get; set; } = 800;

    /// <summary>Provayder ishlamasa so'rov shuncha marta qayta uriniladi.</summary>
    public int MaxRetries { get; set; } = 3;
}
