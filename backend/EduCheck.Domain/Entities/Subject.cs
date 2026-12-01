using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>Fan (masalan, "Dasturlash asoslari"). Fanni o'qituvchi yaratadi va boshqaradi.</summary>
public class Subject : BaseEntity, IOwnedResource
{
    public required string Name { get; set; }
    /// <summary>Qisqa unikal kod, masalan "CS101".</summary>
    public required string Code { get; set; }
    public string? Description { get; set; }

    public Guid TeacherId { get; set; }
    public User? Teacher { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    public Guid OwnerId => TeacherId;
}
