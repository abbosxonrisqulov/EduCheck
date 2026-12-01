using EduCheck.Application.DTOs;

namespace EduCheck.Application.Interfaces;

public interface IHealthService
{
    HealthStatusDto GetStatus();
}
