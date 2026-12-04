using EduCheck.Domain.Common;
using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

public class User : BaseEntity, IOwnedResource
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public required string Email { get; set; }
    /// <summary>Qidiruv va unikal indeks uchun katta harflarga o'tkazilgan email.</summary>
    public required string NormalizedEmail { get; set; }
    public required string PasswordHash { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }

    public UserRole RoleId { get; set; } = UserRole.Student;
    public Role? Role { get; set; }

    public bool IsActive { get; set; } = true;
    /// <summary>Interfeys tili: uz (standart), ru yoki en.</summary>
    public string PreferredLanguage { get; set; } = "uz";
    public DateTime? LastLoginAtUtc { get; set; }
    public int FailedLoginCount { get; private set; }
    public DateTime? LockoutEndUtc { get; private set; }

    public ICollection<GroupMember> GroupMemberships { get; set; } = new List<GroupMember>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public Guid OwnerId => Id;
    public string FullName => $"{FirstName} {LastName}";

    public bool IsLockedOut(DateTime nowUtc) => LockoutEndUtc is { } end && end > nowUtc;

    public void RegisterFailedLogin(DateTime nowUtc)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLoginAttempts)
        {
            LockoutEndUtc = nowUtc.Add(LockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin(DateTime nowUtc)
    {
        FailedLoginCount = 0;
        LockoutEndUtc = null;
        LastLoginAtUtc = nowUtc;
    }

    public void ChangeRole(UserRole role) => RoleId = role;

    public static readonly IReadOnlyList<string> SupportedLanguages = ["uz", "ru", "en"];
}
