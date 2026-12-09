using Message_Service.Domain.Entities;

namespace Message_Service.BL.Interfaces;

public interface IMessageRepository
{
    Task<List<ChatMessage>> GetUserMessagesAsync(int userId);
    Task<List<ChatMessage>> GetThreadMessagesAsync(int userId, int otherUserId);
    Task AddAsync(ChatMessage message);
    Task SaveChangesAsync();
}
