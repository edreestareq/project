using Microsoft.EntityFrameworkCore;
using Payment_Service.Domain.Entities;

namespace Payment_Service.DAL.Context;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(p => p.BookingId).IsUnique();
        });
    }
}
