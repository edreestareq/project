using Message_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Message_Service.DAL.Context;

public class MessageDbContext : DbContext
{
    public MessageDbContext(DbContextOptions<MessageDbContext> options) : base(options) { }
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
}
