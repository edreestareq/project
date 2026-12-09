using Microsoft.EntityFrameworkCore;
using Notification_Service.BL.Interfaces;
using Notification_Service.DAL.Context;
using Notification_Service.Domain.Entities;

namespace Notification_Service.DAL.Repositories.Implementation;

public class NotificationRepository : INotificationRepository
{
    private readonly NotificationDbContext _context;
    public NotificationRepository(NotificationDbContext context) => _context = context;

    public Task<List<Notification>> GetByUserIdAsync(int userId, int take = 20) =>
        _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .ToListAsync();

    public Task<Notification?> GetByIdAsync(int id) =>
        _context.Notifications.FirstOrDefaultAsync(n => n.Id == id);

    public async Task AddAsync(Notification notification)
    {
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();

    public async Task MarkAllReadAsync(int userId)
    {
        var unread = await _context.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread) n.IsRead = true;
        await _context.SaveChangesAsync();
    }
}
