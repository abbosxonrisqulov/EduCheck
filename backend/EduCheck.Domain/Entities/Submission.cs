using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>Talabaning bitta urinishi. Har bir yuborish alohida urinish sifatida saqlanadi (audit).</summary>
public class Submission : BaseEntity, IOwnedResource
{
    public Guid AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public Guid StudentId { get; set; }
    public User? Student { get; set; }

    public required string SourceCode { get; set; }
    public ProgrammingLanguage Language { get; set; }
    public int AttemptNumber { get; set; }
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsLate { get; set; }

    public ICollection<ExecutionJob> ExecutionJobs { get; set; } = new List<ExecutionJob>();
    public Grade? Grade { get; set; }
    public ICollection<AiFeedback> AiFeedbacks { get; set; } = new List<AiFeedback>();

    public Guid OwnerId => StudentId;
}
