using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>Uy vazifasi (topshiriq).</summary>
public class Assignment : BaseEntity, IOwnedResource
{
    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    public required string Title { get; set; }
    public required string Description { get; set; }
    /// <summary>Mavzu (masalan, "Sikllar", "Massivlar"). Kengaytirilgan analitikada mavzular bo'yicha guruhlash uchun.</summary>
    public string? Topic { get; set; }
    public ProgrammingLanguage Language { get; set; } = ProgrammingLanguage.Python;
    public AssignmentDifficulty Difficulty { get; set; } = AssignmentDifficulty.Medium;
    public AssignmentStatus Status { get; private set; } = AssignmentStatus.Draft;

    public DateTime? PublishedAtUtc { get; set; }
    public DateTime DueAtUtc { get; set; }

    public decimal MaxScore { get; set; } = 100;
    /// <summary>0 = cheksiz urinish.</summary>
    public int MaxAttempts { get; set; }
    public int TimeLimitMs { get; set; } = 2000;
    public int MemoryLimitKb { get; set; } = 128 * 1024;

    public ICollection<AssignmentGroup> AssignmentGroups { get; set; } = new List<AssignmentGroup>();
    public ICollection<TestCase> TestCases { get; set; } = new List<TestCase>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public Guid OwnerId => CreatedById;

    /// <summary>Topshiriqni talabalarga e'lon qiladi. Faqat qoralama holatidan.</summary>
    public void Publish(DateTime nowUtc)
    {
        if (Status != AssignmentStatus.Draft)
        {
            throw new InvalidOperationException("Faqat qoralama holatidagi topshiriqni e'lon qilish mumkin.");
        }

        Status = AssignmentStatus.Published;
        PublishedAtUtc = nowUtc;
    }

    /// <summary>Topshiriqni yopadi: yangi yechimlar qabul qilinmaydi.</summary>
    public void Close()
    {
        if (Status != AssignmentStatus.Published)
        {
            throw new InvalidOperationException("Faqat e'lon qilingan topshiriqni yopish mumkin.");
        }

        Status = AssignmentStatus.Closed;
    }

    /// <summary>Yopilgan topshiriqni qayta ochadi (masalan, muddat uzaytirilganda).</summary>
    public void Reopen()
    {
        if (Status != AssignmentStatus.Closed)
        {
            throw new InvalidOperationException("Faqat yopilgan topshiriqni qayta ochish mumkin.");
        }

        Status = AssignmentStatus.Published;
    }
}
