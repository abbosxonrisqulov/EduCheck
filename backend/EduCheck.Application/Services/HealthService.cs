using System.Reflection;
using EduCheck.Application.DTOs;
using EduCheck.Application.Interfaces;

namespace EduCheck.Application.Services;

public sealed class HealthService(IAppEnvironment environment) : IHealthService
{
    private static readonly string Version =
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "1.0.0";

    public HealthStatusDto GetStatus() =>
        new("Healthy", "EduCheck.API", Version, environment.EnvironmentName, DateTime.UtcNow);
}
