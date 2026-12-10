using EduCheck.Application.Interfaces.Ai;
using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;
using Microsoft.Extensions.Options;

namespace EduCheck.Application.Ai;

public interface IAiFeedbackProcessor
{
    /// <summary>Navbatdan olingan bitta so'rovni bajaradi: prompt tuzadi, AI'ni chaqiradi va javobni saqlaydi.</summary>
    Task<AiProcessingOutcome> ProcessAsync(Guid feedbackId, CancellationToken ct = default);
}

public enum AiProcessingOutcome
{
    Ready = 1,
    WillRetry = 2,
    Failed = 3
}

public sealed class AiFeedbackProcessor(
    IAiFeedbackRepository feedbacks,
    IAiAssistant assistant,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IOptions<AiFeedbackOptions> options,
    TimeProvider time) : IAiFeedbackProcessor
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<AiProcessingOutcome> ProcessAsync(Guid feedbackId, CancellationToken ct = default)
    {
        var feedback = await feedbacks.GetForProcessingAsync(feedbackId, ct)
                       ?? throw new InvalidOperationException($"AI so'rovi topilmadi: {feedbackId}");
        var submission = feedback.Submission!;
        feedback.Status = AiFeedbackStatus.Running;
        feedback.StartedAtUtc ??= Now;

        AiCompletion completion;
        try
        {
            var prompt = AiPromptBuilder.Build(BuildContext(submission, feedback.Language), options.Value.MaxOutputTokens);
            completion = await assistant.CompleteAsync(prompt, ct);
        }
        catch (AiAssistantUnavailableException ex)
        {
            feedback.RetryCount++;
            feedback.ErrorMessage = Truncate(ex.Message, 1000);
            if (feedback.RetryCount >= options.Value.MaxRetries)
            {
                feedback.Status = AiFeedbackStatus.Failed;
                feedback.CompletedAtUtc = Now;
                feedback.ErrorMessage = "AI yordamchi hozir javob bermayapti. Keyinroq qayta urining.";
                await unitOfWork.SaveChangesAsync(ct);
                return AiProcessingOutcome.Failed;
            }

            feedback.Status = AiFeedbackStatus.Pending;
            feedback.StartedAtUtc = null;
            await unitOfWork.SaveChangesAsync(ct);
            return AiProcessingOutcome.WillRetry;
        }

        var (explanation, suggestions) = AiPromptBuilder.Parse(completion.Content);
        feedback.Explanation = Truncate(explanation, 8000);
        feedback.Suggestions = Truncate(suggestions, 4000);
        feedback.PromptTokens = completion.PromptTokens;
        feedback.CompletedAtUtc = Now;
        feedback.ErrorMessage = null;
        feedback.Status = string.IsNullOrWhiteSpace(explanation) ? AiFeedbackStatus.Failed : AiFeedbackStatus.Ready;
        feedback.CompletionTokens = completion.CompletionTokens;
        if (feedback.Status == AiFeedbackStatus.Failed)
        {
            feedback.ErrorMessage = "AI bo'sh javob qaytardi.";
        }
        else
        {
            notifications.Add(new Notification
            {
                UserId = feedback.RequestedById,
                Type = NotificationType.FeedbackReady,
                Title = "AI tushuntirishi tayyor",
                Message = $"\"{submission.Assignment?.Title}\" topshirig'i, {submission.AttemptNumber}-urinish bo'yicha tushuntirish tayyor.",
                Link = $"/submissions/{submission.Id}"
            });
        }

        await unitOfWork.SaveChangesAsync(ct);
        return feedback.Status == AiFeedbackStatus.Ready ? AiProcessingOutcome.Ready : AiProcessingOutcome.Failed;
    }

    /// <summary>
    /// AI uchun ruxsat etilgan ma'lumotlar: talaba kodi, topshiriq sharti va oxirgi tekshiruv natijalari.
    /// Yashirin testlarning kirish/chiqishi bu yerda allaqachon olib tashlanadi (prompt builder ham tekshiradi).
    /// </summary>
    public static AiFeedbackContext BuildContext(Submission submission, string language)
    {
        var job = submission.ExecutionJobs
            .Where(j => j.Status == ExecutionJobStatus.Completed)
            .OrderByDescending(j => j.CreatedAtUtc)
            .FirstOrDefault();

        var findings = (job?.Results ?? [])
            .OrderBy(r => r.TestCase!.OrderIndex).ThenBy(r => r.TestCaseId)
            .Select((r, i) =>
            {
                var hidden = r.TestCase!.IsHidden;
                return hidden
                    ? new AiTestFinding(i + 1, true, r.Status, null, null, null,
                        r.Status == TestResultStatus.CompilationError ? r.ErrorOutput : null)
                    : new AiTestFinding(i + 1, false, r.Status, r.TestCase.Input, r.TestCase.ExpectedOutput, r.ActualOutput, r.ErrorOutput);
            })
            .ToList();

        var assignment = submission.Assignment!;
        return new AiFeedbackContext(assignment.Title, assignment.Description, submission.Language, submission.SourceCode, language, findings);
    }

    private static string? Truncate(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max] + "…";
}
