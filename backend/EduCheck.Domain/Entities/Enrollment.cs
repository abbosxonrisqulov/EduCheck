using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>Talabaning fanga yozilishi (enrollments).</summary>
public class Enrollment : BaseEntity
{
    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public Guid StudentId { get; set; }
    public User? Student { get; set; }

    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}
