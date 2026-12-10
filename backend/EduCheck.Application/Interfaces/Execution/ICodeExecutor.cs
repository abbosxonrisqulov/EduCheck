using EduCheck.Domain.Enums;

namespace EduCheck.Application.Interfaces.Execution;

/// <summary>Bitta dasturni bitta kirish bilan izolyatsiyalangan sandbox'da bajarish so'rovi.</summary>
public sealed record ExecutionRequest(
    ProgrammingLanguage Language,
    string SourceCode,
    string Stdin,
    int TimeLimitMs,
    int MemoryLimitKb);

/// <summary>Sandbox'ning xom natijasi (kutilgan chiqish bilan solishtirish Application qatlamida).</summary>
public enum ExecutionOutcomeKind
{
    /// <summary>Dastur normal tugadi (chiqish hali tekshirilmagan).</summary>
    Finished = 1,
    CompilationError = 2,
    RuntimeError = 3,
    TimeLimitExceeded = 4,
    MemoryLimitExceeded = 5,
    /// <summary>Sandbox ichki xatosi: bu talabaning aybi emas.</summary>
    InternalError = 6
}

public sealed record ExecutionOutcome(
    ExecutionOutcomeKind Kind,
    string? Stdout,
    string? Stderr,
    string? CompileOutput,
    int? TimeMs,
    int? MemoryKb);

/// <summary>
/// Kod bajaruvchi (Judge0 yoki boshqa sandbox). Talaba kodi hech qachon API jarayonida bajarilmaydi.
/// Tarmoq/servis xatolarida <see cref="CodeExecutorUnavailableException"/> tashlanadi: bunda vazifa keyinroq qayta uriniladi.
/// </summary>
public interface ICodeExecutor
{
    Task<ExecutionOutcome> ExecuteAsync(ExecutionRequest request, CancellationToken ct = default);
}

/// <summary>Sandbox vaqtincha ishlamayapti (ulanish yo'q, 5xx, timeout).</summary>
public sealed class CodeExecutorUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
