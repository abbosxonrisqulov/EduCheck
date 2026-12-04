using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.Grading;

/// <summary>Talabaga "urinish tekshirildi" bildirishnomasini yozadi (baho bilan bir tranzaksiyada saqlanadi).</summary>
public sealed class NotificationGradingNotifier(INotificationRepository notifications) : IGradingNotifier
{
    public void SubmissionGraded(Submission submission, decimal score, decimal maxScore) => notifications.Add(new Notification
    {
        UserId = submission.StudentId,
        Type = NotificationType.SubmissionGraded,
        Title = "Urinish tekshirildi",
        Message = $"\"{submission.Assignment?.Title}\" topshirig'i, {submission.AttemptNumber}-urinish: {score:0.##} / {maxScore:0.##} ball.",
        Link = $"/submissions/{submission.Id}"
    });
}
