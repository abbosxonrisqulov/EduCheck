using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>Kodni sandbox (Judge0) da bajarish vazifasi. Qayta urinishlar uchun bir nechta bo'lishi mumkin.</summary>
public class ExecutionJob : BaseEntity
{
    public Guid SubmissionId { get; set; }
    public Submission? Submission { get; set; }

    public ExecutionJobStatus Status { get; set; } = ExecutionJobStatus.Queued;
    /// <summary>Tashqi tizimdagi (Judge0) token yoki identifikator.</summary>
    public string? ExternalToken { get; set; }
    public int RetryCount { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }

    public ICollection<ExecutionResult> Results { get; set; } = new List<ExecutionResult>();
}
