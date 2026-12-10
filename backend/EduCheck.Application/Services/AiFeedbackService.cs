using EduCheck.Application.Ai;
using EduCheck.Application.Common;
using EduCheck.Application.Common.Exceptions;
using EduCheck.Application.DTOs.Ai;
using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.Extensions.Options;

namespace EduCheck.Application.Services;

public interface IAiFeedbackService
{
    Task<AiFeedbackListDto> ListAsync(Guid submissionId, Actor actor, CancellationToken ct = default);
    /// <summary>Yangi tushuntirish so'rovini navbatga qo'yadi (javob fon ishlovchisi orqali tayyorlanadi).</summary>
    Task<AiFeedbackDto> RequestAsync(Guid submissionId, RequestAiFeedbackRequest request, Actor actor, CancellationToken ct = default);
}

/// <summary>
/// AI tushuntirishlari: so'rov faqat tekshirilgan urinish uchun, limitlar bilan qabul qilinadi.
/// Talaba faqat o'z urinishiga, o'qituvchi o'z fanidagi urinishlarga so'rov yubora oladi.
/// AI javobi bahoga ta'sir qilmaydi.
/// </summary>
public sealed class AiFeedbackService(
    ISubmissionRepository submissions,
    IAiFeedbackRepository feedbacks,
    IAiAssistant assistant,
    IActivityLogRepository activityLogs,
    IUnitOfWork unitOfWork,
    IOptions<AiFeedbackOptions> options,
    TimeProvider time) : IAiFeedbackService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private AiFeedbackOptions Settings => options.Value;

    public async Task<AiFeedbackListDto> ListAsync(Guid submissionId, Actor actor, CancellationToken ct = default)
    {
        var submission = await GetAccessibleAsync(submissionId, actor, ct);
        var items = await feedbacks.ListForSubmissionAsync(submissionId, ct);
        var remaining = await RemainingTodayAsync(actor, ct);
        var reason = CannotRequestReason(submission, items, remaining);
        return new AiFeedbackListDto(assistant.IsEnabled, reason is null, reason, remaining, items.Select(ToDto).ToList());
    }

    public async Task<AiFeedbackDto> RequestAsync(Guid submissionId, RequestAiFeedbackRequest request, Actor actor, CancellationToken ct = default)
    {
        var submission = await GetAccessibleAsync(submissionId, actor, ct);
        if (!assistant.IsEnabled)
        {
            throw new ServiceUnavailableException("AI yordamchi sozlanmagan.");
        }

        var items = await feedbacks.ListForSubmissionAsync(submissionId, ct);
        var reason = CannotRequestReason(submission, items, await RemainingTodayAsync(actor, ct));
        if (reason is not null)
        {
            throw new ConflictException(reason);
        }

        var language = string.IsNullOrWhiteSpace(request.Language) ? "uz" : request.Language;
        if (!AiPromptBuilder.SupportedLanguages.Contains(language))
        {
            throw new ValidationFailedException("Til uz, ru yoki en bo'lishi kerak.");
        }

        var feedback = new AiFeedback
        {
            SubmissionId = submissionId,
            RequestedById = actor.Id,
            Status = AiFeedbackStatus.Pending,
            Provider = assistant.ProviderName,
            Model = assistant.ModelName,
            Language = language
        };
        feedbacks.Add(feedback);
        activityLogs.Add(new ActivityLog
        {
            Action = "ai_feedback.requested",
            UserId = actor.Id,
            EntityName = nameof(Submission),
            EntityId = submissionId,
            Details = System.Text.Json.JsonSerializer.Serialize(new { provider = assistant.ProviderName, language })
        });
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(feedback);
    }

    private string? CannotRequestReason(Submission submission, IReadOnlyList<AiFeedback> items, int remainingToday)
    {
        if (!assistant.IsEnabled)
        {
            return "AI yordamchi sozlanmagan.";
        }

        if (submission.Status != SubmissionStatus.Completed)
        {
            return "Urinish hali tekshirilmagan.";
        }

        if (items.Any(f => f.Status is AiFeedbackStatus.Pending or AiFeedbackStatus.Running))
        {
            return "Oldingi so'rov hali tayyorlanmoqda.";
        }

        if (items.Count(f => f.Status != AiFeedbackStatus.Failed) >= Settings.MaxRequestsPerSubmission)
        {
            return $"Bu urinish uchun so'rovlar limiti tugadi ({Settings.MaxRequestsPerSubmission} ta).";
        }

        if (remainingToday <= 0)
        {
            return $"Bugungi limit tugadi ({Settings.DailyLimitPerUser} ta). Ertaga qayta urining.";
        }

        return null;
    }

    private async Task<int> RemainingTodayAsync(Actor actor, CancellationToken ct)
    {
        var used = await feedbacks.CountRequestedSinceAsync(actor.Id, Now.AddDays(-1), ct);
        return Math.Max(0, Settings.DailyLimitPerUser - used);
    }

    private async Task<Submission> GetAccessibleAsync(Guid submissionId, Actor actor, CancellationToken ct)
    {
        var submission = await submissions.GetWithDetailsAsync(submissionId, ct) ?? throw new NotFoundException("Urinish topilmadi.");
        if (submission.StudentId == actor.Id || actor.IsAdmin)
        {
            return submission;
        }

        if (actor.Role == UserRole.Teacher && submission.Assignment?.Subject?.TeacherId == actor.Id)
        {
            return submission;
        }

        throw new ForbiddenException("Bu urinishga ruxsatingiz yo'q.");
    }

    public static AiFeedbackDto ToDto(AiFeedback f) => new(
        f.Id, f.Status, f.Provider, f.Model, f.Language, f.Explanation,
        string.IsNullOrWhiteSpace(f.Suggestions)
            ? []
            : f.Suggestions.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        f.ErrorMessage, f.CreatedAtUtc, f.CompletedAtUtc);
}
