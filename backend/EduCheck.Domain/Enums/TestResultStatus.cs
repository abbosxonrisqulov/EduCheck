namespace EduCheck.Domain.Enums;

/// <summary>Bitta test holatining bajarilish natijasi.</summary>
public enum TestResultStatus
{
    Passed = 1,
    WrongAnswer = 2,
    TimeLimitExceeded = 3,
    MemoryLimitExceeded = 4,
    RuntimeError = 5,
    CompilationError = 6,
    InternalError = 7
}
