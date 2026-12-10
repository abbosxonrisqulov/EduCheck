using EduCheck.Domain.Enums;

namespace EduCheck.Infrastructure.ExternalServices.Judge0;

/// <summary>Judge0 sozlamalari (appsettings "Judge0" bo'limi).</summary>
public sealed class Judge0Options
{
    public const string SectionName = "Judge0";

    /// <summary>Masalan http://localhost:2358. Bo'sh bo'lsa, avtomatik tekshirish o'chiq (urinishlar navbatda turadi).</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Judge0 AUTHN_TOKEN (X-Auth-Token sarlavhasi). Maxfiy: user-secrets yoki muhit o'zgaruvchisida.</summary>
    public string? AuthToken { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 60;

    /// <summary>
    /// EduCheck tili → Judge0 language_id. Standart qiymatlar Judge0 CE 1.13.1 uchun
    /// (GET /languages bilan tekshiring va kerak bo'lsa appsettings'da o'zgartiring).
    /// </summary>
    public Dictionary<ProgrammingLanguage, int> LanguageIds { get; set; } = new()
    {
        [ProgrammingLanguage.Python] = 71,     // Python 3.8.1
        [ProgrammingLanguage.CSharp] = 51,     // C# Mono 6.6.0
        [ProgrammingLanguage.Cpp] = 54,        // C++ GCC 9.2.0
        [ProgrammingLanguage.Java] = 62,       // Java OpenJDK 13.0.1 (sinf nomi: Main)
        [ProgrammingLanguage.JavaScript] = 63, // Node.js 12.14.0
        [ProgrammingLanguage.Pascal] = 67      // Free Pascal 3.0.4
    };

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl);
}

/// <summary>Fon ishlovchisi sozlamalari ("Execution" bo'limi).</summary>
public sealed class ExecutionWorkerOptions
{
    public const string SectionName = "Execution";

    /// <summary>
    /// Kod bajaruvchi: "Judge0" (standart, production) yoki "Docker" (development: Judge0 ishlamaydigan
    /// cgroup v2 muhitlar, masalan yangi Docker Desktop/WSL2 uchun; "DockerExecutor" bo'limiga qarang).
    /// </summary>
    public string Provider { get; set; } = "Judge0";

    public bool UsesDocker => string.Equals(Provider?.Trim(), "Docker", StringComparison.OrdinalIgnoreCase);

    /// <summary>Fon ishlovchisi yoqilganmi (testlarda o'chiriladi).</summary>
    public bool WorkerEnabled { get; set; } = true;

    /// <summary>Bir vaqtda tekshiriladigan urinishlar soni.</summary>
    public int Concurrency { get; set; } = 2;

    public int PollIntervalMs { get; set; } = 1000;

    /// <summary>Judge0 javob bermaganda keyingi urinishgacha kutish (soniya).</summary>
    public int RetryDelaySeconds { get; set; } = 20;

    /// <summary>Shuncha vaqt "Running" holatida qolgan vazifa navbatga qaytariladi (server qayta ishga tushgan bo'lishi mumkin).</summary>
    public int StaleAfterMinutes { get; set; } = 10;

    /// <summary>
    /// Ishga tushganda "Running" holatidagi barcha vazifalarni darhol navbatga qaytarish. Faqat API bitta nusxada
    /// ishlaganda xavfsiz (development): aks holda boshqa nusxa tekshirayotgan vazifa ikki marta tekshiriladi.
    /// </summary>
    public bool RequeueRunningOnStartup { get; set; }
}
