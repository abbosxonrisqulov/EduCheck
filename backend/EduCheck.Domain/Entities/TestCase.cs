using EduCheck.Domain.Common;

namespace EduCheck.Domain.Entities;

/// <summary>
/// Avtomatik tekshirish uchun test holati. Yashirin (IsHidden) testlar
/// talabaga ham, AI provayderiga ham yuborilmaydi.
/// </summary>
public class TestCase : BaseEntity
{
    public Guid AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public required string Input { get; set; }
    public required string ExpectedOutput { get; set; }
    public bool IsHidden { get; set; }
    /// <summary>Test og'irligi (ball ulushi).</summary>
    public decimal Weight { get; set; } = 1;
    public int OrderIndex { get; set; }

    public ICollection<ExecutionResult> Results { get; set; } = new List<ExecutionResult>();
}
