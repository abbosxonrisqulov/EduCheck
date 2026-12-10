namespace EduCheck.Infrastructure.ExternalServices.Docker;

/// <summary>
/// "Docker" kod bajaruvchisi sozlamalari (appsettings "DockerExecutor" bo'limi).
/// Faqat <c>Execution:Provider = Docker</c> bo'lganda ishlatiladi.
/// </summary>
public sealed class DockerExecutorOptions
{
    public const string SectionName = "DockerExecutor";

    /// <summary>docker CLI yo'li (PATH'da bo'lsa shunchaki "docker").</summary>
    public string DockerPath { get; set; } = "docker";

    /// <summary>infrastructure/runner/Dockerfile'dan qurilgan image.</summary>
    public string Image { get; set; } = "educheck-runner:1";

    /// <summary>Kompilyatsiya qilinadigan tillarda konteyner xotirasi kamida shuncha (MB): kompilyator uchun.</summary>
    public int CompileMemoryMb { get; set; } = 768;

    /// <summary>Konteynerga beriladigan CPU yadrolari.</summary>
    public double Cpus { get; set; } = 1.0;

    /// <summary>Konteynerdagi jarayon/iplar soni limiti (fork-bomb himoyasi).</summary>
    public int PidsLimit { get; set; } = 128;

    /// <summary>
    /// Konteynerni ishga tushirish va kompilyatsiya uchun qo'shimcha vaqt (soniya). Shundan keyin docker jarayoni
    /// to'xtatiladi va urinish keyinroq qayta tekshiriladi.
    /// </summary>
    public int OverheadTimeoutSeconds { get; set; } = 60;
}
