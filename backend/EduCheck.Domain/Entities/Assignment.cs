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
    public ProgrammingLanguage Language { get; set; } = ProgrammingLanguage.Python;
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Draft;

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
}
