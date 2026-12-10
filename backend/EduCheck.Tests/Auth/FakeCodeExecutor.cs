using EduCheck.Application.Interfaces.Execution;

namespace EduCheck.Tests.Auth;

/// <summary>
/// Judge0 o'rniga oddiy "til": manba kodi buyruq nomi.
/// sum → kirishdagi sonlar yig'indisi; wrong → "0"; compile-error; runtime-error; tle; internal; echo (kirishni chiqaradi); down (servis ishlamaydi).
/// </summary>
public sealed class FakeCodeExecutor : ICodeExecutor
{
    public int Calls;

    public Task<ExecutionOutcome> ExecuteAsync(ExecutionRequest request, CancellationToken ct = default)
    {
        Interlocked.Increment(ref Calls);
        var outcome = request.SourceCode.Trim() switch
        {
            "sum" => Finished(request.Stdin.Split((char[])[' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
                .Sum(x => long.TryParse(x, out var n) ? n : 0) + "\n"),
            "wrong" => Finished("0\n"),
            "compile-error" => new ExecutionOutcome(ExecutionOutcomeKind.CompilationError, null, null, "SyntaxError: invalid syntax", null, null),
            "runtime-error" => new ExecutionOutcome(ExecutionOutcomeKind.RuntimeError, null, "ZeroDivisionError", null, 5, 1000),
            "mle" => new ExecutionOutcome(ExecutionOutcomeKind.MemoryLimitExceeded, null, null, null, 5, request.MemoryLimitKb),
            "tle" => new ExecutionOutcome(ExecutionOutcomeKind.TimeLimitExceeded, null, null, null, request.TimeLimitMs, 1000),
            "internal" => new ExecutionOutcome(ExecutionOutcomeKind.InternalError, null, "box error", null, null, null),
            // Kirishni stdout/stderr'ga chiqaradi: yashirin test ma'lumotini "o'g'irlash" urinishi.
            "echo" => new ExecutionOutcome(ExecutionOutcomeKind.RuntimeError, request.Stdin, "leak:" + request.Stdin, null, 5, 1000),
            "down" => throw new CodeExecutorUnavailableException("connection refused"),
            "crash" => throw new InvalidOperationException("kutilmagan"),
            _ => Finished(string.Empty)
        };
        return Task.FromResult(outcome);
    }

    private static ExecutionOutcome Finished(string stdout) => new(ExecutionOutcomeKind.Finished, stdout, null, null, 12, 3000);
}
