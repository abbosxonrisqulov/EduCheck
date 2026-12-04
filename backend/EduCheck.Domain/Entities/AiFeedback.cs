using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>
/// AI yordamchisining tushuntirishi va tavsiyalari. Bahoga hech qanday ta'sir qilmaydi: baho faqat
/// deterministik testlar asosida qo'yiladi. So'rov navbatga qo'yiladi va fon ishlovchisi tomonidan bajariladi.
/// </summary>
public class AiFeedback : BaseEntity
{
    public Guid SubmissionId { get; set; }
    public Submission? Submission { get; set; }

    /// <summary>So'rovni yuborgan foydalanuvchi (kunlik limit shu bo'yicha hisoblanadi).</summary>
    public Guid RequestedById { get; set; }

    public AiFeedbackStatus Status { get; set; } = AiFeedbackStatus.Pending;
    public required string Provider { get; set; }
    public required string Model { get; set; }
    /// <summary>Javob tili: uz, ru yoki en.</summary>
    public string Language { get; set; } = "uz";
    public string? Explanation { get; set; }
    public string? Suggestions { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int RetryCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
