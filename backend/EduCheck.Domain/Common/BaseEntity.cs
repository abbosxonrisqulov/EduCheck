namespace EduCheck.Domain.Common;

/// <summary>
/// Barcha domen obyektlari uchun asosiy sinf.
/// Domain qatlami hech qanday tashqi kutubxonaga (EF Core, ASP.NET) bog'liq emas.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>UUID v7: vaqt bo'yicha tartiblangan, shuning uchun indekslar uchun qulay.</summary>
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; protected set; }

    public void MarkUpdated() => UpdatedAtUtc = DateTime.UtcNow;
}
