using EduCheck.Domain.Enums;

namespace EduCheck.Application.Common;

/// <summary>So'rovni bajarayotgan foydalanuvchi (tokendan olinadi). Servislar ruxsatni shu orqali tekshiradi.</summary>
public sealed record Actor(Guid Id, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;
}
