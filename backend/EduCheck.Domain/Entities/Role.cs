using EduCheck.Domain.Enums;

namespace EduCheck.Domain.Entities;

/// <summary>
/// Rol ma'lumotnomasi (roles jadvali). Id qiymati <see cref="UserRole"/> enum qiymatiga teng,
/// shuning uchun kodda enum, bazada esa alohida jadval ishlatiladi.
/// </summary>
public class Role
{
    public UserRole Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}
