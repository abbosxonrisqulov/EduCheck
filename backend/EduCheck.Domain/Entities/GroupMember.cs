using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>Talabaning guruhga a'zoligi (group_members).</summary>
public class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public Group? Group { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
}
