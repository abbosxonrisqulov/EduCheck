using EduCheck.Domain.Enums;

namespace EduCheck.Application.Interfaces.Ai;

/// <summary>
/// Provayderdan mustaqil AI yordamchi (OpenAI, Gemini, mahalliy model va h.k.). Infrastructure qatlamida
/// konkret adapter tanlanadi. Yordamchi faqat tushuntiradi va maslahat beradi, baho qo'ymaydi.
/// </summary>
public interface IAiAssistant
{
    /// <summary>Sozlangan va ishlatish mumkinmi.</summary>
    bool IsEnabled { get; }

    /// <summary>Provayder nomi (masalan, "openai", "gemini", "ollama").</summary>
    string ProviderName { get; }

    /// <summary>Model nomi (masalan, "gpt-4o-mini").</summary>
    string ModelName { get; }

    /// <exception cref="AiAssistantUnavailableException">Provayder javob bermadi yoki xato qaytardi.</exception>
    Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken ct = default);
}

/// <summary>Modelga yuboriladigan matn: tizim ko'rsatmasi va foydalanuvchi xabari.</summary>
public sealed record AiPrompt(string SystemMessage, string UserMessage, int MaxOutputTokens);

public sealed record AiCompletion(string Content, int? PromptTokens, int? CompletionTokens);

public sealed class AiAssistantUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>AI tushuntirishi uchun ruxsat etilgan ma'lumotlar. Yashirin testlarning kirish/chiqishi bu yerga hech qachon tushmaydi.</summary>
public sealed record AiFeedbackContext(
    string AssignmentTitle,
    string AssignmentDescription,
    ProgrammingLanguage Language,
    string SourceCode,
    string ResponseLanguage,
    IReadOnlyList<AiTestFinding> Findings);

/// <summary>
/// Bitta test natijasi. Ochiq (namuna) testlar uchun kirish/kutilgan/olingan chiqish beriladi;
/// yashirin testlar uchun faqat holat (masalan, "WrongAnswer") va kompilyatsiya xatosi.
/// </summary>
public sealed record AiTestFinding(
    int Number,
    bool IsHidden,
    TestResultStatus Status,
    string? Input,
    string? ExpectedOutput,
    string? ActualOutput,
    string? ErrorOutput);
