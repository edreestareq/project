using Notification_Service.BL.Common;
using Notification_Service.BL.DTOs;

namespace Notification_Service.BL.Interfaces;

public interface INotificationService
{
    Task<ServiceResult> GetNotificationsAsync(int userId);
    Task<ServiceResult> MarkAsReadAsync(int id);
    Task<ServiceResult> MarkAllReadAsync(int userId);
    Task<ServiceResult> CreateNotificationAsync(CreateNotificationDto dto);
}
