using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>AI yordamchisining tushuntirishi va tavsiyalari (bahoga ta'sir qilmaydi).</summary>
public class AiFeedback : BaseEntity
{
    public Guid SubmissionId { get; set; }
    public Submission? Submission { get; set; }

    public required string Provider { get; set; }
    public required string Model { get; set; }
    /// <summary>Javob tili: uz, ru yoki en.</summary>
    public string Language { get; set; } = "uz";
    public required string Explanation { get; set; }
    public string? Suggestions { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
}
