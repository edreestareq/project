using Message_Service.BL.Interfaces;
using Message_Service.DAL.Context;
using Message_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Message_Service.DAL.Repositories.Implementation;

public class MessageRepository : IMessageRepository
{
    private readonly MessageDbContext _context;
    public MessageRepository(MessageDbContext context) => _context = context;

    public Task<List<ChatMessage>> GetUserMessagesAsync(int userId) =>
        _context.ChatMessages
            .Where(m => m.SenderId == userId || m.ReceiverId == userId)
            .OrderByDescending(m => m.SentAt)
            .ToListAsync();

    public Task<List<ChatMessage>> GetThreadMessagesAsync(int userId, int otherUserId) =>
        _context.ChatMessages
            .Where(m => (m.SenderId == userId && m.ReceiverId == otherUserId) ||
                        (m.SenderId == otherUserId && m.ReceiverId == userId))
            .OrderBy(m => m.SentAt)
            .ToListAsync();

    public async Task AddAsync(ChatMessage message)
    {
        _context.ChatMessages.Add(message);
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
