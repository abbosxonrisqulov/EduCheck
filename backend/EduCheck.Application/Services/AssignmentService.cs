using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentDto>> ListAsync(Guid? subjectId, AssignmentStatus? status, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> GetAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> CreateAsync(SaveAssignmentRequest request, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> UpdateAsync(Guid id, SaveAssignmentRequest request, Actor actor, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> PublishAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> CloseAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<AssignmentDto> ReopenAsync(Guid id, Actor actor, CancellationToken ct = default);

    Task<IReadOnlyList<TestCaseDto>> ListTestCasesAsync(Guid assignmentId, Actor actor, CancellationToken ct = default);
    Task<TestCaseDto> AddTestCaseAsync(Guid assignmentId, SaveTestCaseRequest request, Actor actor, CancellationToken ct = default);
    Task<TestCaseDto> UpdateTestCaseAsync(Guid assignmentId, Guid testCaseId, SaveTestCaseRequest request, Actor actor, CancellationToken ct = default);
    Task DeleteTestCaseAsync(Guid assignmentId, Guid testCaseId, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// Topshiriqlar va ularning test holatlari. Topshiriqni fan o'qituvchisi (yoki Admin) boshqaradi.
/// Hayot sikli: Draft → Published → Closed (→ Published qayta ochilganda).
/// </summary>
public sealed class AssignmentService(
    IAssignmentRepository assignments,
    ISubjectRepository subjects,
    IGroupRepository groups,
    IActivityLogRepository activityLogs,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IAssignmentService
{
    public Task<IReadOnlyList<AssignmentDto>> ListAsync(Guid? subjectId, AssignmentStatus? status, Actor actor, CancellationToken ct = default) =>
        assignments.ListAsync(new AssignmentFilter(actor.IsAdmin ? null : actor.Id, subjectId, status), ct);

    public async Task<AssignmentDto> GetAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        await GetManageableAsync(id, actor, ct);
        return (await assignments.GetDtoAsync(id, ct))!;
    }

    public async Task<AssignmentDto> CreateAsync(SaveAssignmentRequest request, Actor actor, CancellationToken ct = default)
    {
        await EnsureSubjectManageableAsync(request.SubjectId, actor, ct);
        var dueAtUtc = ToUtc(request.DueAtUtc);
        EnsureFuture(dueAtUtc);

        var assignment = new Assignment
        {
            SubjectId = request.SubjectId,
            CreatedById = actor.Id,
            Title = request.Title.Trim(),
            Description = request.Description.Trim()
        };
        Apply(assignment, request, dueAtUtc);
        await SyncGroupsAsync(assignment, request.GroupIds, ct);

        assignments.Add(assignment);
        Log("assignment.created", assignment.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await assignments.GetDtoAsync(assignment.Id, ct))!;
    }

    public async Task<AssignmentDto> UpdateAsync(Guid id, SaveAssignmentRequest request, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetManageableAsync(id, actor, ct);
        var hasSubmissions = await assignments.HasSubmissionsAsync(id, ct);

        if (request.SubjectId != assignment.SubjectId)
        {
            if (assignment.Status != AssignmentStatus.Draft)
            {
                throw new ConflictException("E'lon qilingan topshiriqni boshqa fanga ko'chirib bo'lmaydi.");
            }

            await EnsureSubjectManageableAsync(request.SubjectId, actor, ct);
            assignment.SubjectId = request.SubjectId;
        }

        if (hasSubmissions && request.Language != assignment.Language)
        {
            throw new ConflictException("Topshiriqqa yechimlar yuborilgan, dasturlash tilini o'zgartirib bo'lmaydi.");
        }

        var dueAtUtc = ToUtc(request.DueAtUtc);
        if (dueAtUtc != assignment.DueAtUtc)
        {
            EnsureFuture(dueAtUtc);
        }

        assignment.Title = request.Title.Trim();
        assignment.Description = request.Description.Trim();
        Apply(assignment, request, dueAtUtc);
        await SyncGroupsAsync(assignment, request.GroupIds, ct);

        if (assignment.Status == AssignmentStatus.Published && assignment.AssignmentGroups.Count == 0)
        {
            throw new ValidationFailedException("E'lon qilingan topshiriq kamida bitta guruhga biriktirilgan bo'lishi kerak.");
        }

        Log("assignment.updated", assignment.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await assignments.GetDtoAsync(assignment.Id, ct))!;
    }

    public async Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetManageableAsync(id, actor, ct);
        if (assignment.Status != AssignmentStatus.Draft || await assignments.HasSubmissionsAsync(id, ct))
        {
            throw new ConflictException("Faqat qoralama holatidagi topshiriqni o'chirish mumkin. E'lon qilinganini yoping.");
        }

        assignments.Remove(assignment);
        Log("assignment.deleted", assignment.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<AssignmentDto> PublishAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetManageableAsync(id, actor, ct);
        if (assignment.Status != AssignmentStatus.Draft)
        {
            throw new ConflictException("Topshiriq allaqachon e'lon qilingan.");
        }

        var tests = await assignments.ListTestCasesAsync(id, ct);
        var problems = new List<string>();
        if (tests.Count == 0)
        {
            problems.Add("kamida bitta test holati qo'shing");
        }
        else if (tests.All(t => t.IsHidden))
        {
            problems.Add("kamida bitta ochiq (namunaviy) test bo'lishi kerak, talaba uni ko'rib sinaydi");
        }

        if (assignment.AssignmentGroups.Count == 0)
        {
            problems.Add("topshiriqni kamida bitta guruhga biriktiring");
        }

        if (assignment.DueAtUtc <= Now)
        {
            problems.Add("muddat o'tib ketgan, yangi muddat belgilang");
        }

        if (problems.Count > 0)
        {
            throw new ValidationFailedException("E'lon qilib bo'lmaydi: " + string.Join("; ", problems) + ".");
        }

        assignment.Publish(Now);
        Log("assignment.published", assignment.Id, actor);
        await NotifyPublishedAsync(assignment, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return (await assignments.GetDtoAsync(id, ct))!;
    }

    /// <summary>Biriktirilgan guruhlardagi talabalarga "yangi topshiriq" bildirishnomasi (e'lon bilan bir tranzaksiyada).</summary>
    private async Task NotifyPublishedAsync(Assignment assignment, CancellationToken ct)
    {
        var studentIds = new HashSet<Guid>();
        foreach (var link in assignment.AssignmentGroups)
        {
            studentIds.UnionWith(await groups.GetMemberUserIdsAsync(link.GroupId, ct));
        }

        foreach (var studentId in studentIds)
        {
            notifications.Add(new Notification
            {
                UserId = studentId,
                Type = NotificationType.AssignmentPublished,
                Title = "Yangi topshiriq",
                Message = $"\"{assignment.Title}\" e'lon qilindi. Muddat: {assignment.DueAtUtc:yyyy-MM-dd HH:mm} (UTC).",
                Link = $"/student/assignments/{assignment.Id}"
            });
        }
    }

    public async Task<AssignmentDto> CloseAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetManageableAsync(id, actor, ct);
        if (assignment.Status != AssignmentStatus.Published)
        {
            throw new ConflictException("Faqat e'lon qilingan topshiriqni yopish mumkin.");
        }

        assignment.Close();
        Log("assignment.closed", assignment.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await assignments.GetDtoAsync(id, ct))!;
    }

    public async Task<AssignmentDto> ReopenAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetManageableAsync(id, actor, ct);
        if (assignment.Status != AssignmentStatus.Closed)
        {
            throw new ConflictException("Faqat yopilgan topshiriqni qayta ochish mumkin.");
        }

        if (assignment.DueAtUtc <= Now)
        {
            throw new ValidationFailedException("Muddat o'tib ketgan. Avval topshiriqni tahrirlab, yangi muddat belgilang.");
        }

        assignment.Reopen();
        Log("assignment.reopened", assignment.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return (await assignments.GetDtoAsync(id, ct))!;
    }

    public async Task<IReadOnlyList<TestCaseDto>> ListTestCasesAsync(Guid assignmentId, Actor actor, CancellationToken ct = default)
    {
        await GetManageableAsync(assignmentId, actor, ct);
        var tests = await assignments.ListTestCasesAsync(assignmentId, ct);
        return tests.Select(ToDto).ToList();
    }

    public async Task<TestCaseDto> AddTestCaseAsync(Guid assignmentId, SaveTestCaseRequest request, Actor actor, CancellationToken ct = default)
    {
        await GetEditableForTestsAsync(assignmentId, actor, ct);

        var existing = await assignments.ListTestCasesAsync(assignmentId, ct);
        if (existing.Count >= MaxTestCases)
        {
            throw new ValidationFailedException($"Bitta topshiriqda ko'pi bilan {MaxTestCases} ta test bo'lishi mumkin.");
        }

        var testCase = new TestCase
        {
            AssignmentId = assignmentId,
            Input = NormalizeNewLines(request.Input),
            ExpectedOutput = NormalizeNewLines(request.ExpectedOutput),
            IsHidden = request.IsHidden,
            Weight = request.Weight,
            OrderIndex = request.OrderIndex ?? (existing.Count == 0 ? 1 : existing.Max(t => t.OrderIndex) + 1)
        };

        assignments.AddTestCase(testCase);
        Log("test_case.created", assignmentId, actor, $$"""{"testCaseId":"{{testCase.Id}}"}""");
        await unitOfWork.SaveChangesAsync(ct);

        return ToDto(testCase);
    }

    public async Task<TestCaseDto> UpdateTestCaseAsync(Guid assignmentId, Guid testCaseId, SaveTestCaseRequest request, Actor actor, CancellationToken ct = default)
    {
        await GetEditableForTestsAsync(assignmentId, actor, ct);
        var testCase = await assignments.GetTestCaseAsync(assignmentId, testCaseId, ct)
            ?? throw new NotFoundException("Test holati topilmadi.");

        testCase.Input = NormalizeNewLines(request.Input);
        testCase.ExpectedOutput = NormalizeNewLines(request.ExpectedOutput);
        testCase.IsHidden = request.IsHidden;
        testCase.Weight = request.Weight;
        testCase.OrderIndex = request.OrderIndex ?? testCase.OrderIndex;

        Log("test_case.updated", assignmentId, actor, $$"""{"testCaseId":"{{testCase.Id}}"}""");
        await unitOfWork.SaveChangesAsync(ct);

        return ToDto(testCase);
    }

    public async Task DeleteTestCaseAsync(Guid assignmentId, Guid testCaseId, Actor actor, CancellationToken ct = default)
    {
        var assignment = await GetEditableForTestsAsync(assignmentId, actor, ct);
        var testCase = await assignments.GetTestCaseAsync(assignmentId, testCaseId, ct)
            ?? throw new NotFoundException("Test holati topilmadi.");

        if (assignment.Status != AssignmentStatus.Draft && await assignments.CountTestCasesAsync(assignmentId, ct) <= 1)
        {
            throw new ConflictException("E'lon qilingan topshiriqning oxirgi testini o'chirib bo'lmaydi.");
        }

        assignments.RemoveTestCase(testCase);
        Log("test_case.deleted", assignmentId, actor, $$"""{"testCaseId":"{{testCase.Id}}"}""");
        await unitOfWork.SaveChangesAsync(ct);
    }

    public const int MaxTestCases = 100;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    private async Task<Assignment> GetManageableAsync(Guid id, Actor actor, CancellationToken ct)
    {
        var assignment = await assignments.GetByIdAsync(id, ct) ?? throw new NotFoundException("Topshiriq topilmadi.");
        if (!actor.IsAdmin && assignment.Subject?.TeacherId != actor.Id)
        {
            throw new ForbiddenException("Bu topshiriq sizning faningizga tegishli emas.");
        }

        return assignment;
    }

    /// <summary>
    /// Yechimlar yuborilgandan keyin testlarni o'zgartirish baholashni noaniq qiladi (bir xil kod turli ball oladi),
    /// shuning uchun bunday holatda testlar qulflanadi.
    /// </summary>
    private async Task<Assignment> GetEditableForTestsAsync(Guid assignmentId, Actor actor, CancellationToken ct)
    {
        var assignment = await GetManageableAsync(assignmentId, actor, ct);
        if (assignment.Status == AssignmentStatus.Closed)
        {
            throw new ConflictException("Yopilgan topshiriqning testlarini o'zgartirib bo'lmaydi.");
        }

        if (await assignments.HasSubmissionsAsync(assignmentId, ct))
        {
            throw new ConflictException("Topshiriqqa yechimlar yuborilgan, test holatlari qulflangan.");
        }

        return assignment;
    }

    private async Task EnsureSubjectManageableAsync(Guid subjectId, Actor actor, CancellationToken ct)
    {
        var subject = await subjects.GetByIdAsync(subjectId, ct) ?? throw new ValidationFailedException("Fan topilmadi.");
        SubjectService.EnsureCanManage(subject.TeacherId, actor);
    }

    private async Task SyncGroupsAsync(Assignment assignment, IReadOnlyList<Guid>? groupIds, CancellationToken ct)
    {
        var requested = (groupIds ?? []).Distinct().ToList();
        if (requested.Count > 0)
        {
            var existing = await groups.GetExistingIdsAsync(requested, ct);
            var missing = requested.Except(existing).ToList();
            if (missing.Count > 0)
            {
                throw new ValidationFailedException("Guruh topilmadi: " + string.Join(", ", missing));
            }
        }

        foreach (var link in assignment.AssignmentGroups.Where(l => !requested.Contains(l.GroupId)).ToList())
        {
            assignment.AssignmentGroups.Remove(link);
        }

        var current = assignment.AssignmentGroups.Select(l => l.GroupId).ToHashSet();
        foreach (var groupId in requested.Where(g => !current.Contains(g)))
        {
            var link = new AssignmentGroup { AssignmentId = assignment.Id, GroupId = groupId };
            assignment.AssignmentGroups.Add(link);
            assignments.AddGroupLink(link);
        }
    }

    private static void Apply(Assignment assignment, SaveAssignmentRequest request, DateTime dueAtUtc)
    {
        assignment.Language = request.Language;
        assignment.Difficulty = request.Difficulty;
        assignment.Topic = string.IsNullOrWhiteSpace(request.Topic) ? null : request.Topic.Trim();
        assignment.DueAtUtc = dueAtUtc;
        assignment.MaxScore = request.MaxScore;
        assignment.MaxAttempts = request.MaxAttempts;
        assignment.TimeLimitMs = request.TimeLimitMs;
        assignment.MemoryLimitKb = request.MemoryLimitKb;
    }

    private void EnsureFuture(DateTime dueAtUtc)
    {
        if (dueAtUtc <= Now)
        {
            throw new ValidationFailedException("Topshirish muddati kelajakda bo'lishi kerak.");
        }
    }

    /// <summary>Mijoz vaqtni zonasiz yuborsa ham UTC deb qabul qilinadi (frontend har doim ISO UTC yuboradi).</summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>Windows'dagi \r\n natijani solishtirishga xalaqit bermasligi uchun.</summary>
    private static string NormalizeNewLines(string value) => value.Replace("\r\n", "\n");

    private static TestCaseDto ToDto(TestCase t) => new(t.Id, t.Input, t.ExpectedOutput, t.IsHidden, t.Weight, t.OrderIndex);

    private void Log(string action, Guid assignmentId, Actor actor, string? details = null) => activityLogs.Add(new ActivityLog
    {
        Action = action,
        UserId = actor.Id,
        EntityName = nameof(Assignment),
        EntityId = assignmentId,
        Details = details
    });
}
