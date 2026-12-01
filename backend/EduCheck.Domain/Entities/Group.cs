using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>O'quv guruhi (masalan, "IT-21"). Guruh kuratori o'qituvchi bo'lishi mumkin.</summary>
public class Group : BaseEntity
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public short? AcademicYear { get; set; }

    public Guid? CuratorId { get; set; }
    public User? Curator { get; set; }

    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<AssignmentGroup> AssignmentGroups { get; set; } = new List<AssignmentGroup>();
}
