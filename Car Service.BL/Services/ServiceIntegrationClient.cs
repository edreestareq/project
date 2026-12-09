using System.Net.Http.Json;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Car_Service.BL.Services;

public class ServiceIntegrationClient : IServiceIntegrationClient
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<ServiceIntegrationClient> _logger;

    public ServiceIntegrationClient(IHttpClientFactory httpFactory, IConfiguration config, ILogger<ServiceIntegrationClient> logger)
    {
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    private string AuthBase => _config["ServiceUrls:AuthService"] ?? "http://localhost:7006";
    private string PaymentBase => _config["ServiceUrls:PaymentService"] ?? "http://localhost:7002";
    private string NotificationBase => _config["ServiceUrls:NotificationService"] ?? "http://localhost:7004";

    public async Task<UserSummary?> GetUserAsync(int id)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.GetAsync($"{AuthBase}/api/auth/internal/users/{id}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<UserSummary>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch user {UserId} from Auth Service", id);
            return null;
        }
    }

    public async Task<Dictionary<int, UserSummary>> GetUsersMapAsync(IEnumerable<int> ids)
    {
        var distinct = ids.Where(i => i > 0).Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<int, UserSummary>();

        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.PostAsJsonAsync($"{AuthBase}/api/auth/internal/users/batch", distinct);
            if (!resp.IsSuccessStatusCode) return new Dictionary<int, UserSummary>();
            var list = await resp.Content.ReadFromJsonAsync<List<UserSummary>>() ?? new();
            return list.ToDictionary(u => u.Id, u => u);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to batch-fetch users from Auth Service");
            return new Dictionary<int, UserSummary>();
        }
    }

    public async Task<Dictionary<int, PaymentSummary>> GetPaymentsByBookingsAsync(IEnumerable<int> bookingIds)
    {
        var distinct = bookingIds.Where(i => i > 0).Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<int, PaymentSummary>();

        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.PostAsJsonAsync($"{PaymentBase}/api/payments/internal/by-bookings", distinct);
            if (!resp.IsSuccessStatusCode) return new Dictionary<int, PaymentSummary>();
            var list = await resp.Content.ReadFromJsonAsync<List<PaymentSummary>>() ?? new();
            return list.GroupBy(p => p.BookingId).ToDictionary(g => g.Key, g => g.First());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to batch-fetch payments from Payment Service");
            return new Dictionary<int, PaymentSummary>();
        }
    }

    public async Task SendNotificationAsync(int userId, string title, string content, string type)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            await client.PostAsJsonAsync($"{NotificationBase}/api/notifications/internal", new
            {
                userId,
                title,
                content,
                type
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send notification to Notification Service");
        }
    }

    public async Task AppendAdminLogAsync(string actionType, string targetEntity, string details)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            await client.PostAsJsonAsync($"{AuthBase}/api/admin/internal/logs", new
            {
                actionType,
                targetEntity,
                details
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to append admin log in Auth Service");
        }
    }

    public async Task SuspendUserAsync(int userId)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            await client.PatchAsync($"{AuthBase}/api/admin/internal/users/{userId}/suspend", null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to suspend user {UserId} in Auth Service", userId);
        }
    }
}
