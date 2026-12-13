using Car_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Car_Service.DAL.Context;

public class CarDbContext : DbContext
{
    public CarDbContext(DbContextOptions<CarDbContext> options) : base(options) { }

    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarImage> CarImages => Set<CarImage>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Report> Reports => Set<Report>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Car>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Cars_Price_Positive", "[Price] > 0");
                t.HasCheckConstraint("CK_Cars_Mileage_NonNegative", "[Mileage] >= 0");
                t.HasCheckConstraint("CK_Cars_Year_Valid", "[Year] >= 1900 AND [Year] <= 2100");
            });

            entity.HasMany(c => c.Images)
                .WithOne()
                .HasForeignKey(img => img.CarId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(c => c.Reviews)
                .WithOne(r => r.Car)
                .HasForeignKey(r => r.CarId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Bookings_Status_Valid", "[BookingStatus] IN (N'Pending', N'Approved', N'Cancelled', N'Completed')");
                t.HasCheckConstraint("CK_Bookings_PurchaseMode_Valid", "[PurchaseMode] IN (N'Standard', N'Instant')");
            });

            entity.HasOne(b => b.Car)
                .WithMany()
                .HasForeignKey(b => b.CarId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
