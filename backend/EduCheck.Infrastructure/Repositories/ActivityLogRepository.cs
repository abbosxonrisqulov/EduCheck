using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;

namespace EduCheck.Infrastructure.Repositories;

public sealed class ActivityLogRepository(ApplicationDbContext db) : IActivityLogRepository
{
    public void Add(ActivityLog log) => db.ActivityLogs.Add(log);
}
