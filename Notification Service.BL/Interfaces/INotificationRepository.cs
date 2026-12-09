using Notification_Service.Domain.Entities;

namespace Notification_Service.BL.Interfaces;

public interface INotificationRepository
{
    Task<List<Notification>> GetByUserIdAsync(int userId, int take = 20);
    Task<Notification?> GetByIdAsync(int id);
    Task AddAsync(Notification notification);
    Task SaveChangesAsync();
    Task MarkAllReadAsync(int userId);
}
