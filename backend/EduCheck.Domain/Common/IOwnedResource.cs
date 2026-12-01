namespace EduCheck.Domain.Common;

/// <summary>
/// Muayyan foydalanuvchiga tegishli resurs (masalan, talabaning urinishi yoki bildirishnoma).
/// "Resurs egasi" ruxsatini tekshirishda ishlatiladi.
/// </summary>
public interface IOwnedResource
{
    Guid OwnerId { get; }
}
