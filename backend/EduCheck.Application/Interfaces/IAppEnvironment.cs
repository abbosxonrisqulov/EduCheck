namespace EduCheck.Application.Interfaces;

/// <summary>
/// Application qatlami ASP.NET'ga bog'lanmasligi uchun muhit nomini abstraksiya qiladi.
/// </summary>
public interface IAppEnvironment
{
    string EnvironmentName { get; }
}
