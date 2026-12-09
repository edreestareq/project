using Microsoft.EntityFrameworkCore;
using Notification_Service.Domain.Entities;

namespace Notification_Service.DAL.Context;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }
    public DbSet<Notification> Notifications => Set<Notification>();
}
