using System.Net.Http.Json;
using Message_Service.BL.Common;
using Message_Service.BL.DTOs;
using Message_Service.BL.Interfaces;
using Message_Service.Domain.Common;
using Message_Service.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Message_Service.BL.Services;

public class MessageService : IMessageService
{
    private readonly IMessageRepository _repo;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<MessageService> _logger;

    public MessageService(
        IMessageRepository repo,
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<MessageService> logger)
    {
        _repo = repo;
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    private string AuthBase => _config["ServiceUrls:AuthService"] ?? "http://localhost:7006";
    private string CarBase => _config["ServiceUrls:CarService"] ?? "http://localhost:7001";
    private string NotificationBase => _config["ServiceUrls:NotificationService"] ?? "http://localhost:7004";

    private async Task<Dictionary<int, UserRef>> FetchUsersAsync(IEnumerable<int> ids)
    {
        var distinct = ids.Where(i => i > 0).Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<int, UserRef>();
        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.PostAsJsonAsync($"{AuthBase}/api/auth/internal/users/batch", distinct);
            if (!resp.IsSuccessStatusCode) return new Dictionary<int, UserRef>();
            var list = await resp.Content.ReadFromJsonAsync<List<UserRef>>() ?? new();
            return list.ToDictionary(u => u.Id, u => u);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch users in Message Service");
            return new Dictionary<int, UserRef>();
        }
    }

    private async Task<Dictionary<int, CarRef>> FetchCarsAsync(IEnumerable<int> ids)
    {
        var distinct = ids.Where(i => i > 0).Distinct().ToList();
        if (distinct.Count == 0) return new Dictionary<int, CarRef>();
        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.PostAsJsonAsync($"{CarBase}/api/cars/internal/batch", distinct);
            if (!resp.IsSuccessStatusCode) return new Dictionary<int, CarRef>();
            var list = await resp.Content.ReadFromJsonAsync<List<CarRef>>() ?? new();
            return list.ToDictionary(c => c.Id, c => c);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch cars in Message Service");
            return new Dictionary<int, CarRef>();
        }
    }

    public async Task<ServiceResult> GetConversationsAsync(int userId)
    {
        var messages = await _repo.GetUserMessagesAsync(userId);
        var users = await FetchUsersAsync(messages.SelectMany(m => new[] { m.SenderId, m.ReceiverId }));
        var cars = await FetchCarsAsync(messages.Where(m => m.CarId.HasValue).Select(m => m.CarId!.Value));

        foreach (var m in messages)
        {
            if (users.TryGetValue(m.SenderId, out var s)) m.Sender = s;
            if (users.TryGetValue(m.ReceiverId, out var r)) m.Receiver = r;
            if (m.CarId.HasValue && cars.TryGetValue(m.CarId.Value, out var c)) m.Car = c;
        }

        var groups = messages
            .GroupBy(m => m.SenderId == userId ? m.ReceiverId : m.SenderId)
            .Select(g =>
            {
                var lastMsg = g.First();
                var otherId = lastMsg.SenderId == userId ? lastMsg.ReceiverId : lastMsg.SenderId;
                users.TryGetValue(otherId, out var otherUser);
                var unreadCount = g.Count(m => m.ReceiverId == userId && !m.IsRead);
                return new
                {
                    OtherUserId = otherId,
                    OtherUserName = otherUser?.FullName ?? $"User #{otherId}",
                    OtherUserRole = otherUser?.Role ?? "Buyer",
                    OtherUserAvatar = otherUser?.ProfilePicture,
                    IsVerified = otherUser?.IsVerified ?? false,
                    LastMessage = lastMsg.Content,
                    LastMessageTime = lastMsg.SentAt,
                    Car = lastMsg.Car,
                    UnreadCount = unreadCount
                };
            })
            .ToList();

        return ServiceResult.Ok(groups);
    }

    public async Task<ServiceResult> GetThreadAsync(int userId, int otherUserId, int? carId)
    {
        var thread = await _repo.GetThreadMessagesAsync(userId, otherUserId);

        var unread = thread.Where(m => m.ReceiverId == userId && !m.IsRead).ToList();
        if (unread.Count > 0)
        {
            unread.ForEach(m => m.IsRead = true);
            await _repo.SaveChangesAsync();
        }

        var users = await FetchUsersAsync(new[] { userId, otherUserId });
        var carIds = thread.Where(m => m.CarId.HasValue).Select(m => m.CarId!.Value).ToList();
        if (carId.HasValue) carIds.Add(carId.Value);
        var cars = await FetchCarsAsync(carIds);

        foreach (var m in thread)
        {
            if (users.TryGetValue(m.SenderId, out var s)) m.Sender = s;
            if (users.TryGetValue(m.ReceiverId, out var r)) m.Receiver = r;
            if (m.CarId.HasValue && cars.TryGetValue(m.CarId.Value, out var c)) m.Car = c;
        }

        CarRef? carContext = null;
        if (carId.HasValue && cars.TryGetValue(carId.Value, out var explicitCar))
            carContext = explicitCar;
        else if (thread.Any(m => m.Car != null))
            carContext = thread.Last(m => m.Car != null).Car;

        users.TryGetValue(otherUserId, out var otherUser);

        return ServiceResult.Ok(new
        {
            Messages = thread,
            CarContext = carContext,
            OtherUser = otherUser
        });
    }

    public async Task<ServiceResult> SendMessageAsync(SendMessageDto dto, int senderId)
    {
        if (senderId == dto.ReceiverId)
            return ServiceResult.BadRequest("لا يمكنك مراسلة نفسك.");

        var users = await FetchUsersAsync(new[] { senderId, dto.ReceiverId });
        if (!users.TryGetValue(senderId, out var sender) || !users.TryGetValue(dto.ReceiverId, out var receiver))
            return ServiceResult.BadRequest("Invalid sender or receiver.");

        if (sender.Role == "Admin" || receiver.Role == "Admin")
            return ServiceResult.Forbidden("Direct buyer-seller messaging is only available for Buyers and Sellers.");

        var message = new ChatMessage
        {
            SenderId = senderId,
            ReceiverId = dto.ReceiverId,
            CarId = dto.CarId,
            Content = dto.Content.Trim(),
            SentAt = DateTime.UtcNow,
            IsRead = false
        };

        await _repo.AddAsync(message);
        message.Sender = sender;
        message.Receiver = receiver;

        try
        {
            var client = _httpFactory.CreateClient();
            await client.PostAsJsonAsync($"{NotificationBase}/api/notifications/internal", new
            {
                userId = dto.ReceiverId,
                title = $"New message from {sender.FullName}",
                content = dto.Content.Length > 80 ? dto.Content[..77] + "..." : dto.Content,
                type = "Message"
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to dispatch chat notification");
        }

        return ServiceResult.Ok(message);
    }
}
