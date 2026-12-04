using EduCheck.Application.Interfaces.Persistence;
using EduCheck.Domain.Entities;
using EduCheck.Infrastructure.Persistence;

namespace EduCheck.Infrastructure.Repositories;

public sealed class NotificationRepository(ApplicationDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);
}
