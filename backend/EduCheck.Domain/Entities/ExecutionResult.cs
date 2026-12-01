using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>Bitta test holatining bajarilish natijasi.</summary>
public class ExecutionResult : BaseEntity
{
    public Guid ExecutionJobId { get; set; }
    public ExecutionJob? ExecutionJob { get; set; }

    public Guid TestCaseId { get; set; }
    public TestCase? TestCase { get; set; }

    public TestResultStatus Status { get; set; }
    public string? ActualOutput { get; set; }
    public string? ErrorOutput { get; set; }
    public int? ExecutionTimeMs { get; set; }
    public int? MemoryUsedKb { get; set; }
}
