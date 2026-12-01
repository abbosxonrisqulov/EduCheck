namespace EduCheck.Domain.Enums;

/// <summary>Sandbox (Judge0) navbatidagi bajarish vazifasining holati.</summary>
public enum ExecutionJobStatus
{
    Queued = 1,
    Running = 2,
    Completed = 3,
    Failed = 4,
    Cancelled = 5
}
