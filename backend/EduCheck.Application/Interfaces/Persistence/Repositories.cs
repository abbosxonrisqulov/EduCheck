using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.DTOs.Audit;
using EduCheck.Application.DTOs.Calendar;
using EduCheck.Application.DTOs.Groups;
using EduCheck.Application.DTOs.Notifications;
using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Interfaces.Persistence;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListAsync(UserFilter filter, int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(UserFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    void Add(User user);
}

/// <summary>Foydalanuvchilar ro'yxati filtri: rol va ism/email bo'yicha qidiruv.</summary>
public sealed record UserFilter(UserRole? Role = null, string? Search = null, bool? IsActive = null);

public interface IRefreshTokenRepository
{
    /// <summary>Token xeshi bo'yicha qidiradi (foydalanuvchi bilan birga).</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveForUserAsync(Guid userId, DateTime nowUtc, CancellationToken ct = default);
    void Add(RefreshToken token);
}

public interface IActivityLogRepository
{
    void Add(ActivityLog log);
    Task<IReadOnlyList<AuditLogDto>> ListAsync(AuditLogFilter filter, int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(AuditLogFilter filter, CancellationToken ct = default);
}

public interface ISubjectRepository
{
    Task<Subject?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<SubjectDto?> GetDtoAsync(Guid id, CancellationToken ct = default);
    /// <summary><paramref name="teacherId"/> berilsa, faqat shu o'qituvchining fanlari.</summary>
    Task<IReadOnlyList<SubjectDto>> ListAsync(Guid? teacherId, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct = default);
    Task<bool> HasAssignmentsAsync(Guid id, CancellationToken ct = default);
    void Add(Subject subject);
    void Remove(Subject subject);
}

public interface IGroupRepository
{
    Task<Group?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<GroupDto?> GetDtoAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<GroupDto>> ListAsync(CancellationToken ct = default);
    Task<IReadOnlyList<GroupMemberDto>> ListMembersAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetMemberUserIdsAsync(Guid groupId, CancellationToken ct = default);
    Task<GroupMember?> GetMemberAsync(Guid groupId, Guid userId, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct = default);
    /// <summary>Berilgan identifikatorlardan bazada mavjud bo'lganlarini qaytaradi.</summary>
    Task<IReadOnlyList<Guid>> GetExistingIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    void Add(Group group);
    void Remove(Group group);
    void AddMember(GroupMember member);
    void RemoveMember(GroupMember member);
}

public interface IAssignmentRepository
{
    /// <summary>Topshiriq fan va guruh bog'lanishlari bilan (o'zgartirish uchun kuzatiladi).</summary>
    Task<Assignment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AssignmentDto?> GetDtoAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AssignmentDto>> ListAsync(AssignmentFilter filter, CancellationToken ct = default);
    Task<bool> HasSubmissionsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<TestCase>> ListTestCasesAsync(Guid assignmentId, CancellationToken ct = default);
    Task<TestCase?> GetTestCaseAsync(Guid assignmentId, Guid testCaseId, CancellationToken ct = default);
    Task<int> CountTestCasesAsync(Guid assignmentId, CancellationToken ct = default);
    void Add(Assignment assignment);
    void Remove(Assignment assignment);
    /// <summary>Yangi guruh bog'lanishini qo'shadi (Id oldindan berilgani uchun EF uni yangi deb bilishi shart).</summary>
    void AddGroupLink(AssignmentGroup link);
    void AddTestCase(TestCase testCase);
    void RemoveTestCase(TestCase testCase);
}

public interface ISubmissionRepository
{
    /// <summary>Talabaga ko'rinadigan topshiriqlar: e'lon qilingan/yopilgan va talaba a'zo bo'lgan guruhga berilgan.</summary>
    Task<IReadOnlyList<StudentAssignmentDto>> ListStudentAssignmentsAsync(Guid studentId, CancellationToken ct = default);
    Task<StudentAssignmentDto?> GetStudentAssignmentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default);
    Task<int> CountAttemptsAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default);
    Task<DateTime?> GetLastSubmittedAtAsync(Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<SubmissionSummaryDto>> ListForStudentAsync(Guid assignmentId, Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<TeacherSubmissionDto>> ListForAssignmentAsync(Guid assignmentId, CancellationToken ct = default);
    /// <summary>Urinish: topshiriq (fan bilan), talaba, baho va oxirgi bajarish natijalari bilan.</summary>
    Task<Submission?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);
    void Add(Submission submission);
    void AddJob(ExecutionJob job);
}

public interface IExecutionJobRepository
{
    /// <summary>Navbatdagi eng eski vazifani atomik ravishda "Running" holatiga o'tkazadi (bir nechta ishlovchi xavfsiz).</summary>
    Task<Guid?> ClaimNextAsync(DateTime nowUtc, CancellationToken ct = default);
    /// <summary>Vazifa: urinish, topshiriq va uning testlari, mavjud baho bilan.</summary>
    Task<ExecutionJob?> GetForProcessingAsync(Guid jobId, CancellationToken ct = default);
    /// <summary>Ishlovchi to'xtab qolgan (masalan, server qayta ishga tushgan) vazifalarni navbatga qaytaradi.</summary>
    Task<int> RequeueStaleAsync(DateTime startedBeforeUtc, CancellationToken ct = default);
    void AddResult(ExecutionResult result);
    void AddGrade(Grade grade);
}

public interface INotificationRepository
{
    void Add(Notification notification);

    Task<IReadOnlyList<NotificationDto>> ListAsync(Guid userId, bool unreadOnly, int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(Guid userId, bool unreadOnly, CancellationToken ct = default);
    /// <summary>Foydalanuvchining bitta bildirishnomasi (kuzatiladi). Boshqa foydalanuvchiniki bo'lsa null.</summary>
    Task<Notification?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default);
    /// <summary>Barcha o'qilmaganlarni o'qilgan deb belgilaydi, belgilanganlar sonini qaytaradi.</summary>
    Task<int> MarkAllReadAsync(Guid userId, DateTime nowUtc, CancellationToken ct = default);

    /// <summary>
    /// Muddati [fromUtc; toUtc] oralig'ida tugaydigan e'lon qilingan topshiriqlar bo'yicha hali yechim yubormagan
    /// va eslatma olmagan talabalar.
    /// </summary>
    Task<IReadOnlyList<DeadlineReminderCandidate>> ListDeadlineReminderCandidatesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
}

public sealed record DeadlineReminderCandidate(Guid StudentId, Guid AssignmentId, string AssignmentTitle, DateTime DueAtUtc);

public interface IAiFeedbackRepository
{
    Task<IReadOnlyList<AiFeedback>> ListForSubmissionAsync(Guid submissionId, CancellationToken ct = default);
    Task<int> CountForSubmissionAsync(Guid submissionId, CancellationToken ct = default);
    /// <summary>Foydalanuvchining berilgan vaqtdan beri yuborgan so'rovlari (muvaffaqiyatsizlari ham hisoblanadi).</summary>
    Task<int> CountRequestedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken ct = default);
    /// <summary>Navbatdagi eng eski so'rovni atomik ravishda "Running" holatiga o'tkazadi.</summary>
    Task<Guid?> ClaimNextAsync(DateTime nowUtc, CancellationToken ct = default);
    /// <summary>So'rov: urinish, topshiriq va urinishning oxirgi bajarish natijalari (testlar bilan).</summary>
    Task<AiFeedback?> GetForProcessingAsync(Guid id, CancellationToken ct = default);
    Task<int> RequeueStaleAsync(DateTime startedBeforeUtc, CancellationToken ct = default);
    void Add(AiFeedback feedback);
}

public sealed record StudentInfo(Guid Id, string FirstName, string LastName, string Email, string GroupNames)
{
    public string FullName => $"{LastName} {FirstName}";
}

public sealed record SubmissionScoreRow(
    Guid Id, Guid StudentId, Guid AssignmentId, int AttemptNumber, DateTime SubmittedAtUtc, bool IsLate,
    SubmissionStatus Status, decimal? FinalScore);

public sealed record TestResultRow(Guid SubmissionId, int OrderIndex, bool IsHidden, TestResultStatus Status, Guid TestCaseId = default);

/// <summary>Analitika uchun topshiriq (mavzu va qiyinlik bilan).</summary>
public sealed record AnalyticsAssignmentRow(
    Guid Id, string Title, string SubjectName, string? Topic, AssignmentDifficulty Difficulty, decimal MaxScore, DateTime DueAtUtc);

/// <summary>Topshiriq berilgan guruhdagi bitta talaba.</summary>
public sealed record AssignmentGroupStudentRow(Guid AssignmentId, Guid GroupId, string GroupName, Guid StudentId);

/// <summary>Talaba yechimining manba kodi (o'xshashlikni aniqlash uchun).</summary>
public sealed record SubmissionSourceRow(Guid SubmissionId, Guid StudentId, string FirstName, string LastName, int AttemptNumber,
    DateTime SubmittedAtUtc, string SourceCode)
{
    public string FullName => $"{LastName} {FirstName}";
}

public sealed record GroupInfo(Guid Id, string Name);

/// <summary>Statistika uchun xom ma'lumotlar. Hisob-kitob Application qatlamida (StatisticsService).</summary>
public interface IStatisticsRepository
{
    /// <summary>Topshiriq berilgan guruhlardagi talabalar (guruh nomlari bilan).</summary>
    Task<IReadOnlyList<StudentInfo>> ListAssignedStudentsAsync(Guid assignmentId, CancellationToken ct = default);
    Task<IReadOnlyList<StudentInfo>> ListGroupStudentsAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<SubmissionScoreRow>> ListSubmissionScoresAsync(IReadOnlyCollection<Guid> assignmentIds, CancellationToken ct = default);
    /// <summary>Har bir urinishning oxirgi yakunlangan tekshiruvidagi test natijalari.</summary>
    Task<IReadOnlyList<TestResultRow>> ListLatestResultsAsync(IReadOnlyCollection<Guid> submissionIds, CancellationToken ct = default);
    /// <summary>Guruhga berilgan e'lon qilingan/yopilgan topshiriqlar. teacherId berilsa, faqat shu o'qituvchi fanlaridagilar.</summary>
    Task<IReadOnlyList<RatingAssignmentDto>> ListGroupAssignmentsAsync(Guid groupId, Guid? teacherId, Guid? subjectId, CancellationToken ct = default);
    Task<IReadOnlyList<GroupInfo>> ListStudentGroupsAsync(Guid studentId, CancellationToken ct = default);
    Task<OverviewDto> GetOverviewAsync(DateTime nowUtc, CancellationToken ct = default);

    /// <summary>
    /// E'lon qilingan/yopilgan topshiriqlar. teacherId berilsa, faqat shu o'qituvchi fanlaridagilar;
    /// groupId berilsa, faqat shu guruhga berilganlar.
    /// </summary>
    Task<IReadOnlyList<AnalyticsAssignmentRow>> ListAnalyticsAssignmentsAsync(Guid? teacherId, Guid? subjectId, Guid? groupId,
        CancellationToken ct = default);
    /// <summary>Topshiriqlar berilgan guruhlardagi talabalar (har bir topshiriq-guruh-talaba uchun bitta qator).</summary>
    Task<IReadOnlyList<AssignmentGroupStudentRow>> ListAssignmentGroupStudentsAsync(IReadOnlyCollection<Guid> assignmentIds,
        CancellationToken ct = default);
    /// <summary>Har bir talabaning topshiriq bo'yicha oxirgi urinishi (manba kodi bilan).</summary>
    Task<IReadOnlyList<SubmissionSourceRow>> ListLatestSourcesAsync(Guid assignmentId, CancellationToken ct = default);
    /// <summary>Talabaning barcha urinishlari (ball bilan).</summary>
    Task<IReadOnlyList<SubmissionScoreRow>> ListStudentScoresAsync(Guid studentId, CancellationToken ct = default);
}

/// <summary>Topshiriqlar filtri. <see cref="TeacherId"/> berilsa, faqat shu o'qituvchi fanlaridagi topshiriqlar.</summary>
public sealed record AssignmentFilter(Guid? TeacherId = null, Guid? SubjectId = null, AssignmentStatus? Status = null);

public interface ICalendarRepository
{
    /// <summary>Hodisa (o'zgartirish uchun kuzatiladi).</summary>
    Task<CalendarEvent?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<CalendarEventDto?> GetDtoAsync(Guid id, CancellationToken ct = default);
    /// <summary>
    /// Foydalanuvchiga ko'rinadigan hodisalar [fromUtc; toUtc) oralig'ida: o'zi yaratganlari, a'zo yoki kurator bo'lgan
    /// guruhlarning hodisalari. <paramref name="allGroupEvents"/> = true bo'lsa (administrator), barcha guruh hodisalari.
    /// </summary>
    Task<IReadOnlyList<CalendarEventDto>> ListVisibleAsync(Guid userId, bool allGroupEvents, DateTime fromUtc, DateTime toUtc,
        CancellationToken ct = default);
    /// <summary>[fromUtc; toUtc] oralig'ida boshlanadigan va hali eslatma yuborilmagan hodisalar (kuzatiladi).</summary>
    Task<IReadOnlyList<CalendarEvent>> ListPendingRemindersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    /// <summary>Foydalanuvchi a'zo yoki kurator bo'lgan guruhlar.</summary>
    Task<bool> CanSeeGroupAsync(Guid userId, Guid groupId, CancellationToken ct = default);
    void Add(CalendarEvent calendarEvent);
    void Remove(CalendarEvent calendarEvent);
}

/// <summary>Bir nechta repozitoriydagi o'zgarishlarni bitta tranzaksiyada saqlaydi.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
