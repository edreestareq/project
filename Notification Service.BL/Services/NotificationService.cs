using Notification_Service.BL.Common;
using Notification_Service.BL.DTOs;
using Notification_Service.BL.Interfaces;
using Notification_Service.Domain.Entities;

namespace Notification_Service.BL.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repo;
    public NotificationService(INotificationRepository repo) => _repo = repo;

    public async Task<ServiceResult> GetNotificationsAsync(int userId)
    {
        var notifs = await _repo.GetByUserIdAsync(userId, 20);
        return ServiceResult.Ok(new
        {
            UnreadCount = notifs.Count(n => !n.IsRead),
            Notifications = notifs
        });
    }

    public async Task<ServiceResult> MarkAsReadAsync(int id)
    {
        var notif = await _repo.GetByIdAsync(id);
        if (notif == null) return ServiceResult.NotFound("Notification not found.");

        notif.IsRead = true;
        await _repo.SaveChangesAsync();
        return ServiceResult.Ok(new { success = true });
    }

    public async Task<ServiceResult> MarkAllReadAsync(int userId)
    {
        await _repo.MarkAllReadAsync(userId);
        return ServiceResult.Ok(new { success = true });
    }

    public async Task<ServiceResult> CreateNotificationAsync(CreateNotificationDto dto)
    {
        var n = new Notification
        {
            UserId = dto.UserId,
            Title = dto.Title,
            Content = dto.Content,
            Type = string.IsNullOrWhiteSpace(dto.Type) ? "General" : dto.Type,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        await _repo.AddAsync(n);
        return ServiceResult.Created(n);
    }
}
