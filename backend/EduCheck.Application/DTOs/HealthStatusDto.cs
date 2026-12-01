namespace EduCheck.Application.DTOs;

public sealed record HealthStatusDto(
    string Status,
    string Service,
    string Version,
    string Environment,
    DateTime TimestampUtc);
