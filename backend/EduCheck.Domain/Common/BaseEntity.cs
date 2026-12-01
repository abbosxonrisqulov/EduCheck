namespace EduCheck.Domain.Common;

/// <summary>
/// Barcha domen obyektlari uchun asosiy sinf.
/// Domain qatlami hech qanday tashqi kutubxonaga bog'liq emas.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; protected set; }

    public void MarkUpdated() => UpdatedAtUtc = DateTime.UtcNow;
}
