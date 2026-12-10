using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Services;

public interface ISubjectService
{
    Task<IReadOnlyList<SubjectDto>> ListAsync(Actor actor, CancellationToken ct = default);
    Task<SubjectDto> GetAsync(Guid id, Actor actor, CancellationToken ct = default);
    Task<SubjectDto> CreateAsync(SaveSubjectRequest request, Actor actor, CancellationToken ct = default);
    Task<SubjectDto> UpdateAsync(Guid id, SaveSubjectRequest request, Actor actor, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// Fanlar. Admin barcha fanlarni boshqaradi; o'qituvchi faqat o'ziga biriktirilgan fanlarni ko'radi va o'zgartiradi.
/// </summary>
public sealed class SubjectService(
    ISubjectRepository subjects,
    IUserRepository users,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork) : ISubjectService
{
    public Task<IReadOnlyList<SubjectDto>> ListAsync(Actor actor, CancellationToken ct = default) =>
        subjects.ListAsync(actor.IsAdmin ? null : actor.Id, ct);

    public async Task<SubjectDto> GetAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var dto = await subjects.GetDtoAsync(id, ct) ?? throw new NotFoundException("Fan topilmadi.");
        EnsureCanManage(dto.TeacherId, actor);
        return dto;
    }

    public async Task<SubjectDto> CreateAsync(SaveSubjectRequest request, Actor actor, CancellationToken ct = default)
    {
        var teacherId = await ResolveTeacherAsync(request.TeacherId, actor, ct);
        var code = NormalizeCode(request.Code);
        if (await subjects.CodeExistsAsync(code, null, ct))
        {
            throw new ConflictException($"'{code}' kodli fan allaqachon mavjud.");
        }

        var subject = new Subject
        {
            Name = request.Name.Trim(),
            Code = code,
            Description = TrimToNull(request.Description),
            TeacherId = teacherId
        };

        subjects.Add(subject);
        Log("subject.created", subject.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return await GetAsync(subject.Id, actor, ct);
    }

    public async Task<SubjectDto> UpdateAsync(Guid id, SaveSubjectRequest request, Actor actor, CancellationToken ct = default)
    {
        var subject = await subjects.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fan topilmadi.");
        EnsureCanManage(subject.TeacherId, actor);

        var code = NormalizeCode(request.Code);
        if (code != subject.Code && await subjects.CodeExistsAsync(code, id, ct))
        {
            throw new ConflictException($"'{code}' kodli fan allaqachon mavjud.");
        }

        // O'qituvchini faqat Admin almashtira oladi; o'qituvchi yuborgan TeacherId e'tiborga olinmaydi.
        if (actor.IsAdmin && request.TeacherId is { } newTeacherId && newTeacherId != subject.TeacherId)
        {
            subject.TeacherId = await ResolveTeacherAsync(newTeacherId, actor, ct);
        }

        subject.Name = request.Name.Trim();
        subject.Code = code;
        subject.Description = TrimToNull(request.Description);

        Log("subject.updated", subject.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);

        return await GetAsync(subject.Id, actor, ct);
    }

    public async Task DeleteAsync(Guid id, Actor actor, CancellationToken ct = default)
    {
        var subject = await subjects.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fan topilmadi.");
        EnsureCanManage(subject.TeacherId, actor);

        // Topshiriqlar (va ularning urinishlari) tasodifan o'chib ketmasligi uchun.
        if (await subjects.HasAssignmentsAsync(id, ct))
        {
            throw new ConflictException("Fanda topshiriqlar bor. Avval topshiriqlarni o'chiring.");
        }

        subjects.Remove(subject);
        Log("subject.deleted", subject.Id, actor);
        await unitOfWork.SaveChangesAsync(ct);
    }

    internal static void EnsureCanManage(Guid teacherId, Actor actor)
    {
        if (!actor.IsAdmin && teacherId != actor.Id)
        {
            throw new ForbiddenException("Bu fan sizga biriktirilmagan.");
        }
    }

    private async Task<Guid> ResolveTeacherAsync(Guid? requested, Actor actor, CancellationToken ct)
    {
        if (!actor.IsAdmin)
        {
            return actor.Id;
        }

        if (requested is not { } teacherId)
        {
            throw new ValidationFailedException("Fan uchun o'qituvchini tanlang (teacherId).");
        }

        var teacher = await users.GetByIdAsync(teacherId, ct);
        if (teacher is null || teacher.RoleId != UserRole.Teacher || !teacher.IsActive)
        {
            throw new ValidationFailedException("Tanlangan foydalanuvchi faol o'qituvchi emas.");
        }

        return teacher.Id;
    }

    private void Log(string action, Guid subjectId, Actor actor) => activityLogs.Add(new ActivityLog
    {
        Action = action,
        UserId = actor.Id,
        EntityName = nameof(Subject),
        EntityId = subjectId
    });

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    internal static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
