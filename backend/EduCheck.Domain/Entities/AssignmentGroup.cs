using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>Topshiriq qaysi guruhlarga berilgani (assignment_groups).</summary>
public class AssignmentGroup : BaseEntity
{
    public Guid AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public Guid GroupId { get; set; }
    public Group? Group { get; set; }

    /// <summary>Shu guruh uchun alohida muddat (bo'sh bo'lsa, topshiriq muddati amal qiladi).</summary>
    public DateTime? DueAtUtcOverride { get; set; }
}
