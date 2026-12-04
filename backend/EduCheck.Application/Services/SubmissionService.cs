using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Grading;
using EduCheck.Application.Interfaces.Execution;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface ISubmissionService
{
    Task<IReadOnlyList<StudentAssignmentDto>> ListMyAssignmentsAsync(Guid studentId, CancellationToken ct = default);
    Task<StudentAssignmentDetailsDto> GetMyAssignmentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default);
    Task<SubmissionSummaryDto> SubmitAsync(Guid assignmentId, Guid studentId, string sourceCode, CancellationToken ct = default);
    Task<IReadOnlyList<SubmissionSummaryDto>> ListMySubmissionsAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<TeacherSubmissionDto>> ListForAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct = default);
    Task<SubmissionDetailsDto> GetAsync(Guid submissionId, Actor actor, CancellationToken ct = default);
    Task<IReadOnlyList<RunResultDto>> RunAsync(Guid assignmentId, Guid studentId, RunCodeRequest request, CancellationToken ct = default);
    Task<SubmissionDetailsDto> OverrideGradeAsync(Guid submissionId, OverrideGradeRequest request, Actor actor, CancellationToken ct = default);
    Task<SubmissionDetailsDto> RegradeAsync(Guid submissionId, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// Talaba tomoni: o'z topshiriqlarini ko'rish va yechim yuborish. Har bir yuborish alohida urinish sifatida saqlanadi
/// va bajarish navbatiga (execution_jobs) qo'yiladi. Kod shu jarayonda bajarilmaydi: uni sandbox ishlovchisi oladi.
/// </summary>
public sealed class SubmissionService(
    ISubmissionRepository submissions,
    IAssignmentRepository assignments,
    ICodeExecutor executor,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ISubmissionService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public Task<IReadOnlyList<StudentAssignmentDto>> ListMyAssignmentsAsync(Guid studentId, CancellationToken ct = default) =>
        submissions.ListStudentAssignmentsAsync(studentId, ct);

    public async Task<StudentAssignmentDetailsDto> GetMyAssignmentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default)
    {
        var dto = await GetVisibleAsync(assignmentId, studentId, ct);
        var assignment = (await assignments.GetByIdAsync(assignmentId, ct))!;
        var tests = await assignments.ListTestCasesAsync(assignmentId, ct);

        var samples = tests.Where(t => !t.IsHidden)
            .Select(t => new SampleTestDto(t.OrderIndex, t.Input, t.ExpectedOutput))
            .ToList();

        var reason = CannotSubmitReason(dto, await submissions.GetLastSubmittedAtAsync(studentId, ct), checkInterval: false);
        return new StudentAssignmentDetailsDto(
            dto, assignment.Description, assignment.TimeLimitMs, assignment.MemoryLimitKb,
            samples, tests.Count(t => t.IsHidden), reason is null, reason);
    }

    public async Task<SubmissionSummaryDto> SubmitAsync(Guid assignmentId, Guid studentId, string sourceCode, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
        {
            throw new ValidationFailedException("Kod bo'sh.");
        }

        var dto = await GetVisibleAsync(assignmentId, studentId, ct);
        var reason = CannotSubmitReason(dto, await submissions.GetLastSubmittedAtAsync(studentId, ct), checkInterval: true);
        if (reason is not null)
        {
            throw new ValidationFailedException(reason);
        }

        var submission = new Submission
        {
            AssignmentId = assignmentId,
            StudentId = studentId,
            SourceCode = sourceCode.Replace("\r\n", "\n"),
            Language = dto.Language,
            AttemptNumber = dto.AttemptsUsed + 1,
            Status = SubmissionStatus.Pending,
            SubmittedAtUtc = Now,
            IsLate = false
        };
        submissions.Add(submission);
        submissions.AddJob(new ExecutionJob { SubmissionId = submission.Id });
        activityLogs.Add(new ActivityLog
        {
            Action = "submission.created",
            UserId = studentId,
            EntityName = nameof(Submission),
            EntityId = submission.Id,
            Details = $$"""{"assignmentId":"{{assignmentId}}","attempt":{{submission.AttemptNumber}}}"""
        });

        // Bir vaqtdagi ikki so'rov bir xil urinish raqamini olsa, unikal indeks ikkinchisini rad etadi (409).
        await unitOfWork.SaveChangesAsync(ct);

        return new SubmissionSummaryDto(
            submission.Id, assignmentId, submission.AttemptNumber, submission.Language, submission.Status,
            submission.SubmittedAtUtc, submission.IsLate, null, null, null, null);
    }

    public async Task<IReadOnlyList<SubmissionSummaryDto>> ListMySubmissionsAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default)
    {
        await GetVisibleAsync(assignmentId, studentId, ct);
        return await submissions.ListForStudentAsync(assignmentId, studentId, ct);
    }

    public async Task<IReadOnlyList<TeacherSubmissionDto>> ListForAssignmentAsync(Guid assignmentId, Actor actor, CancellationToken ct = default)
    {
        var assignment = await assignments.GetByIdAsync(assignmentId, ct) ?? throw new NotFoundException("Topshiriq topilmadi.");
        EnsureTeacherAccess(assignment, actor);
        return await submissions.ListForAssignmentAsync(assignmentId, ct);
    }

    public async Task<SubmissionDetailsDto> GetAsync(Guid submissionId, Actor actor, CancellationToken ct = default)
    {
        var submission = await submissions.GetWithDetailsAsync(submissionId, ct) ?? throw new NotFoundException("Urinish topilmadi.");
        var isOwner = submission.StudentId == actor.Id;
        if (!isOwner)
        {
            EnsureTeacherAccess(submission.Assignment!, actor);
        }

        // Talaba yashirin testlarning kirish/chiqishini ko'rmaydi (o'qituvchi va Admin ko'radi).
        var revealHidden = !isOwner || actor.Role != UserRole.Student;
        var job = submission.ExecutionJobs.OrderByDescending(j => j.CreatedAtUtc).FirstOrDefault();
        var results = job?.Results
            .OrderBy(r => r.TestCase!.OrderIndex)
            .Select(r =>
            {
                var hidden = r.TestCase!.IsHidden;
                var show = !hidden || revealHidden;
                return new TestResultDto(
                    r.TestCase.OrderIndex, hidden, r.Status, r.ExecutionTimeMs, r.MemoryUsedKb,
                    show ? r.TestCase.Input : null,
                    show ? r.TestCase.ExpectedOutput : null,
                    show ? r.ActualOutput : null,
                    show ? r.ErrorOutput : null);
            })
            .ToList() ?? [];

        var grade = submission.Grade is { } g
            ? new GradeDto(g.AutoScore, g.OverrideScore, g.FinalScore, g.MaxScore, g.PassedTests, g.TotalTests, g.TeacherComment, g.GradedAtUtc)
            : null;

        return new SubmissionDetailsDto(
            submission.Id, submission.AssignmentId, submission.Assignment!.Title, submission.StudentId,
            submission.Student is { } s ? $"{s.LastName} {s.FirstName}" : string.Empty,
            submission.AttemptNumber, submission.Language, submission.Status, submission.SubmittedAtUtc, submission.IsLate,
            submission.SourceCode, job?.ErrorMessage, grade, results);
    }

    public async Task<IReadOnlyList<RunResultDto>> RunAsync(Guid assignmentId, Guid studentId, RunCodeRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.SourceCode))
        {
            throw new ValidationFailedException("Kod bo'sh.");
        }

        var dto = await GetVisibleAsync(assignmentId, studentId, ct);
        var assignment = (await assignments.GetByIdAsync(assignmentId, ct))!;

        // Faqat ochiq testlar yoki talabaning o'z kirishi: yashirin testlar bu yerda hech qachon ishlatilmaydi.
        var inputs = request.CustomInput is { } custom
            ? [(OrderIndex: (int?)null, Input: custom, Expected: (string?)null)]
            : (await assignments.ListTestCasesAsync(assignmentId, ct))
                .Where(t => !t.IsHidden)
                .Select(t => (OrderIndex: (int?)t.OrderIndex, t.Input, Expected: (string?)t.ExpectedOutput))
                .ToList();

        var results = new List<RunResultDto>();
        foreach (var (orderIndex, input, expected) in inputs)
        {
            ExecutionOutcome outcome;
            try
            {
                outcome = await executor.ExecuteAsync(
                    new ExecutionRequest(dto.Language, request.SourceCode, input, assignment.TimeLimitMs, assignment.MemoryLimitKb), ct);
            }
            catch (CodeExecutorUnavailableException ex)
            {
                throw new ServiceUnavailableException("Kod tekshirish tizimi hozir ishlamayapti: " + ex.Message);
            }

            TestResultStatus? status = expected is null && outcome.Kind == ExecutionOutcomeKind.Finished
                ? null
                : GradingService.MapStatus(outcome, expected ?? string.Empty);
            results.Add(new RunResultDto(orderIndex, input, expected, status, outcome.Stdout,
                outcome.CompileOutput ?? outcome.Stderr, outcome.TimeMs, outcome.MemoryKb));

            if (outcome.Kind == ExecutionOutcomeKind.CompilationError)
            {
                break; // qolgan testlarda ham xuddi shu xato
            }
        }

        return results;
    }

    public async Task<SubmissionDetailsDto> OverrideGradeAsync(Guid submissionId, OverrideGradeRequest request, Actor actor, CancellationToken ct = default)
    {
        var submission = await submissions.GetWithDetailsAsync(submissionId, ct) ?? throw new NotFoundException("Urinish topilmadi.");
        EnsureTeacherAccess(submission.Assignment!, actor);
        var grade = submission.Grade ?? throw new ConflictException("Urinish hali tekshirilmagan. Avtomatik baho chiqqandan keyin o'zgartiring.");

        if (request.OverrideScore is { } score && score > grade.MaxScore)
        {
            throw new ValidationFailedException($"Ball {grade.MaxScore} dan oshmasligi kerak.");
        }

        grade.OverrideScore = request.OverrideScore;
        grade.TeacherComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        grade.GradedById = actor.Id;
        var overrideText = request.OverrideScore?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null";
        activityLogs.Add(new ActivityLog
        {
            Action = "grade.overridden",
            UserId = actor.Id,
            EntityName = nameof(Submission),
            EntityId = submission.Id,
            Details = $$"""{"autoScore":{{grade.AutoScore}},"overrideScore":{{overrideText}}}"""
        });
        await unitOfWork.SaveChangesAsync(ct);

        return await GetAsync(submissionId, actor, ct);
    }

    public async Task<SubmissionDetailsDto> RegradeAsync(Guid submissionId, Actor actor, CancellationToken ct = default)
    {
        var submission = await submissions.GetWithDetailsAsync(submissionId, ct) ?? throw new NotFoundException("Urinish topilmadi.");
        EnsureTeacherAccess(submission.Assignment!, actor);
        if (submission.Status is SubmissionStatus.Pending or SubmissionStatus.Running)
        {
            throw new ConflictException("Urinish allaqachon tekshirilmoqda.");
        }

        // Har bir qayta tekshiruv yangi vazifa: eski natijalar tarixda qoladi.
        submission.Status = SubmissionStatus.Pending;
        submissions.AddJob(new ExecutionJob { SubmissionId = submission.Id });
        activityLogs.Add(new ActivityLog { Action = "submission.regrade_requested", UserId = actor.Id, EntityName = nameof(Submission), EntityId = submission.Id });
        await unitOfWork.SaveChangesAsync(ct);

        return await GetAsync(submissionId, actor, ct);
    }

    private async Task<StudentAssignmentDto> GetVisibleAsync(Guid assignmentId, Guid studentId, CancellationToken ct) =>
        await submissions.GetStudentAssignmentAsync(assignmentId, studentId, ct)
        ?? throw new NotFoundException("Topshiriq topilmadi yoki sizga berilmagan.");

    private string? CannotSubmitReason(StudentAssignmentDto dto, DateTime? lastSubmittedAt, bool checkInterval)
    {
        if (dto.Status != AssignmentStatus.Published)
        {
            return "Topshiriq yopilgan, yechim qabul qilinmaydi.";
        }

        if (Now > dto.DueAtUtc)
        {
            return "Topshirish muddati tugagan.";
        }

        if (dto.MaxAttempts > 0 && dto.AttemptsUsed >= dto.MaxAttempts)
        {
            return $"Urinishlar soni tugadi ({dto.MaxAttempts} ta).";
        }

        if (checkInterval && lastSubmittedAt is { } last && Now - last < SubmissionRules.MinInterval)
        {
            return $"Juda tez yuboryapsiz. {SubmissionRules.MinInterval.TotalSeconds:0} soniyadan so'ng qayta urining.";
        }

        return null;
    }

    private static void EnsureTeacherAccess(Assignment assignment, Actor actor)
    {
        if (actor.IsAdmin)
        {
            return;
        }

        if (actor.Role != UserRole.Teacher || assignment.Subject?.TeacherId != actor.Id)
        {
            throw new ForbiddenException("Bu urinishni ko'rishga ruxsatingiz yo'q.");
        }
    }
}
