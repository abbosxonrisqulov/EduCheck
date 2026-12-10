using EduCheck.Application.Interfaces.Execution;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Grading;

public interface IGradingService
{
    /// <summary>Bitta bajarish vazifasini tekshiradi: barcha testlarni sandbox'da ishlatadi, natija va bahoni saqlaydi.</summary>
    Task<GradingOutcome> ProcessAsync(Guid jobId, CancellationToken ct = default);

    /// <summary>
    /// Tekshirish kutilmagan xato bilan to'xtaganda (masalan, natijani saqlab bo'lmadi): vazifa "Running" holatida
    /// qolmasligi uchun qayta urinish sifatida hisoblanadi, 3 martadan keyin xato bilan yopiladi.
    /// Yangi (toza) DbContext bilan chaqirilishi kerak.
    /// </summary>
    Task<GradingOutcome> RecordUnexpectedErrorAsync(Guid jobId, string error, CancellationToken ct = default);
}

public enum GradingOutcome
{
    Graded = 1,
    /// <summary>Sandbox ishlamadi, vazifa navbatga qaytarildi (ishlovchi biroz kutishi kerak).</summary>
    WillRetry = 2,
    Failed = 3
}

/// <summary>
/// Avtomatik baholash. Har bir test navbat bilan bajariladi, chiqish <see cref="OutputComparer"/> bilan solishtiriladi,
/// ball <see cref="ScoreCalculator"/> bo'yicha og'irlikka mutanosib hisoblanadi. Qoidalar deterministik:
/// bir xil kod va testlar har doim bir xil ball beradi. AI bahoga ta'sir qilmaydi.
/// </summary>
public sealed class GradingService(
    IExecutionJobRepository jobs,
    ICodeExecutor executor,
    IActivityLogRepository activityLogs,
    IGradingNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IGradingService
{
    /// <summary>Sandbox ishlamasa vazifa shuncha marta qayta uriniladi.</summary>
    public const int MaxRetries = 3;
    private const int MaxStoredOutput = 8 * 1024;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<GradingOutcome> ProcessAsync(Guid jobId, CancellationToken ct = default)
    {
        var job = await jobs.GetForProcessingAsync(jobId, ct) ?? throw new InvalidOperationException($"Vazifa topilmadi: {jobId}");
        var submission = job.Submission!;
        var assignment = submission.Assignment!;
        var tests = assignment.TestCases.OrderBy(t => t.OrderIndex).ThenBy(t => t.Id).ToList();

        job.Status = ExecutionJobStatus.Running;
        job.StartedAtUtc ??= Now;
        submission.Status = SubmissionStatus.Running;
        await unitOfWork.SaveChangesAsync(ct);

        List<ExecutionResult> results;
        try
        {
            results = await RunTestsAsync(job, submission, assignment, tests, ct);
        }
        catch (CodeExecutorUnavailableException ex)
        {
            return await HandleUnavailableAsync(job, submission, ex.Message, ct);
        }


        foreach (var result in results)
        {
            jobs.AddResult(result);
        }

        var passedById = results.ToDictionary(r => r.TestCaseId, r => r.Status == TestResultStatus.Passed);
        var score = ScoreCalculator.Calculate(assignment.MaxScore, tests.Select(t => (t.Weight, passedById[t.Id])));
        var passedCount = passedById.Count(p => p.Value);

        if (submission.Grade is { } grade)
        {
            // Qayta tekshirishda o'qituvchining qo'lda qo'ygan bahosi va izohi saqlanadi.
            grade.AutoScore = score;
            grade.MaxScore = assignment.MaxScore;
            grade.PassedTests = passedCount;
            grade.TotalTests = tests.Count;
            grade.GradedAtUtc = Now;
        }
        else
        {
            jobs.AddGrade(new Grade
            {
                SubmissionId = submission.Id,
                AutoScore = score,
                MaxScore = assignment.MaxScore,
                PassedTests = passedCount,
                TotalTests = tests.Count,
                GradedAtUtc = Now
            });
        }

        job.Status = ExecutionJobStatus.Completed;
        job.FinishedAtUtc = Now;
        job.ErrorMessage = null;
        submission.Status = SubmissionStatus.Completed;
        activityLogs.Add(new ActivityLog
        {
            Action = "submission.graded",
            EntityName = nameof(Submission),
            EntityId = submission.Id,
            // JSON serializer: tizim madaniyatidan qat'i nazar (masalan, uz-UZ da 12,5) to'g'ri JSON.
            Details = System.Text.Json.JsonSerializer.Serialize(new { score, passed = passedCount, total = tests.Count })
        });
        notifier.SubmissionGraded(submission, score, assignment.MaxScore);
        await unitOfWork.SaveChangesAsync(ct);
        return GradingOutcome.Graded;
    }

    public async Task<GradingOutcome> RecordUnexpectedErrorAsync(Guid jobId, string error, CancellationToken ct = default)
    {
        var job = await jobs.GetForProcessingAsync(jobId, ct) ?? throw new InvalidOperationException($"Vazifa topilmadi: {jobId}");
        if (job.Status is not ExecutionJobStatus.Running)
        {
            return job.Status == ExecutionJobStatus.Failed ? GradingOutcome.Failed : GradingOutcome.WillRetry;
        }

        return await HandleUnavailableAsync(job, job.Submission!, "Kutilmagan xato: " + error, ct);
    }

    private async Task<List<ExecutionResult>> RunTestsAsync(
        ExecutionJob job, Submission submission, Assignment assignment, List<TestCase> tests, CancellationToken ct)
    {
        var results = new List<ExecutionResult>(tests.Count);
        ExecutionOutcome? compileError = null;

        foreach (var test in tests)
        {
            if (compileError is not null)
            {
                // Kompilyatsiya xatosi barcha testlar uchun bir xil: sandbox'ni qayta chaqirish shart emas.
                results.Add(NewResult(job, test, TestResultStatus.CompilationError, compileError));
                continue;
            }

            var outcome = await executor.ExecuteAsync(
                new ExecutionRequest(submission.Language, submission.SourceCode, test.Input, assignment.TimeLimitMs, assignment.MemoryLimitKb), ct);

            if (outcome.Kind == ExecutionOutcomeKind.InternalError)
            {
                throw new CodeExecutorUnavailableException("Sandbox ichki xatosi: " + Truncate(outcome.Stderr ?? outcome.CompileOutput, 500));
            }

            if (outcome.Kind == ExecutionOutcomeKind.CompilationError)
            {
                compileError = outcome;
            }

            results.Add(NewResult(job, test, MapStatus(outcome, test.ExpectedOutput), outcome));
        }

        return results;
    }

    private async Task<GradingOutcome> HandleUnavailableAsync(ExecutionJob job, Submission submission, string error, CancellationToken ct)
    {
        job.RetryCount++;
        job.ErrorMessage = Truncate(error, 4000);
        if (job.RetryCount >= MaxRetries)
        {
            job.Status = ExecutionJobStatus.Failed;
            job.FinishedAtUtc = Now;
            submission.Status = SubmissionStatus.Failed;
            job.ErrorMessage = "Tekshirish tizimi vaqtincha ishlamayapti. O'qituvchingizga xabar bering. " + job.ErrorMessage;
        }
        else
        {
            job.Status = ExecutionJobStatus.Queued;
            job.StartedAtUtc = null;
            submission.Status = SubmissionStatus.Pending;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return job.Status == ExecutionJobStatus.Failed ? GradingOutcome.Failed : GradingOutcome.WillRetry;
    }

    public static TestResultStatus MapStatus(ExecutionOutcome outcome, string expectedOutput) => outcome.Kind switch
    {
        ExecutionOutcomeKind.Finished => OutputComparer.AreEqual(expectedOutput, outcome.Stdout)
            ? TestResultStatus.Passed
            : TestResultStatus.WrongAnswer,
        ExecutionOutcomeKind.CompilationError => TestResultStatus.CompilationError,
        ExecutionOutcomeKind.RuntimeError => TestResultStatus.RuntimeError,
        ExecutionOutcomeKind.TimeLimitExceeded => TestResultStatus.TimeLimitExceeded,
        ExecutionOutcomeKind.MemoryLimitExceeded => TestResultStatus.MemoryLimitExceeded,
        _ => TestResultStatus.InternalError
    };

    private static ExecutionResult NewResult(ExecutionJob job, TestCase test, TestResultStatus status, ExecutionOutcome outcome) => new()
    {
        ExecutionJobId = job.Id,
        TestCaseId = test.Id,
        Status = status,
        ActualOutput = Truncate(outcome.Stdout, MaxStoredOutput),
        ErrorOutput = Truncate(outcome.CompileOutput ?? outcome.Stderr, MaxStoredOutput),
        ExecutionTimeMs = outcome.TimeMs,
        MemoryUsedKb = outcome.MemoryKb
    };

    private static string? Truncate(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max] + "\n…(qisqartirildi)";
}

/// <summary>Baho tayyor bo'lganda xabar berish (bildirishnoma). 9-haftada to'liq bildirishnomalar tizimi ulanadi.</summary>
public interface IGradingNotifier
{
    void SubmissionGraded(Submission submission, decimal score, decimal maxScore);
}
