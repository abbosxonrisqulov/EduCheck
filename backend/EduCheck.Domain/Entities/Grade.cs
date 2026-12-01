using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>
/// Urinish bahosi. Ball faqat test natijalaridan hisoblanadi (AI bahoni belgilamaydi).
/// O'qituvchi izoh bilan bahoni qo'lda o'zgartirishi mumkin.
/// </summary>
public class Grade : BaseEntity
{
    public Guid SubmissionId { get; set; }
    public Submission? Submission { get; set; }

    public decimal AutoScore { get; set; }
    public decimal MaxScore { get; set; }
    public int PassedTests { get; set; }
    public int TotalTests { get; set; }

    public decimal? OverrideScore { get; set; }
    public string? TeacherComment { get; set; }
    public Guid? GradedById { get; set; }
    public User? GradedBy { get; set; }
    public DateTime GradedAtUtc { get; set; } = DateTime.UtcNow;

    public decimal FinalScore => OverrideScore ?? AutoScore;
}
