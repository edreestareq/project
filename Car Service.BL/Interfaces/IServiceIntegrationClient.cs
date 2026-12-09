using Car_Service.Domain.Common;

namespace Car_Service.BL.Interfaces;

public interface IServiceIntegrationClient
{
    Task<UserSummary?> GetUserAsync(int id);
    Task<Dictionary<int, UserSummary>> GetUsersMapAsync(IEnumerable<int> ids);
    Task<Dictionary<int, PaymentSummary>> GetPaymentsByBookingsAsync(IEnumerable<int> bookingIds);
    Task SendNotificationAsync(int userId, string title, string content, string type);
    Task AppendAdminLogAsync(string actionType, string targetEntity, string details);
    Task SuspendUserAsync(int userId);
}
