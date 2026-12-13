using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.DAL.Context;
using Car_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Car_Service.DAL.Repositories.Implementation;

public class CarRepository : ICarRepository
{
    private readonly CarDbContext _context;
    public CarRepository(CarDbContext context) => _context = context;

    public async Task<(int Total, List<Car> Items)> GetMarketplaceCarsAsync(CarFilterDto filter)
    {
        var query = _context.Cars
            .Include(c => c.Images)
            .Where(c => c.Status == "Available" || c.Status == "Reserved")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            var q = filter.SearchQuery.ToLower().Trim();
            query = query.Where(c => c.Brand.ToLower().Contains(q) ||
                                     c.Model.ToLower().Contains(q) ||
                                     c.Description.ToLower().Contains(q) ||
                                     c.FuelType.ToLower().Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(filter.Brand))
            query = query.Where(c => c.Brand.ToLower() == filter.Brand.ToLower().Trim());

        if (!string.IsNullOrWhiteSpace(filter.Model))
            query = query.Where(c => c.Model.ToLower().Contains(filter.Model.ToLower().Trim()));

        if (filter.MinYear.HasValue) query = query.Where(c => c.Year >= filter.MinYear.Value);
        if (filter.MaxYear.HasValue) query = query.Where(c => c.Year <= filter.MaxYear.Value);
        if (filter.MinPrice.HasValue) query = query.Where(c => c.Price >= filter.MinPrice.Value);
        if (filter.MaxPrice.HasValue) query = query.Where(c => c.Price <= filter.MaxPrice.Value);
        if (filter.MaxMileage.HasValue) query = query.Where(c => c.Mileage <= filter.MaxMileage.Value);
        if (!string.IsNullOrWhiteSpace(filter.FuelType)) query = query.Where(c => c.FuelType.ToLower() == filter.FuelType.ToLower().Trim());
        if (!string.IsNullOrWhiteSpace(filter.Transmission)) query = query.Where(c => c.Transmission.ToLower() == filter.Transmission.ToLower().Trim());
        if (!string.IsNullOrWhiteSpace(filter.Location)) query = query.Where(c => c.Location.ToLower().Contains(filter.Location.ToLower().Trim()));

        query = filter.SortBy switch
        {
            "price_asc" => query.OrderBy(c => c.Price),
            "price_desc" => query.OrderByDescending(c => c.Price),
            "year_desc" => query.OrderByDescending(c => c.Year),
            "mileage_asc" => query.OrderBy(c => c.Mileage),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        if (filter.Page < 1)
            throw new ArgumentOutOfRangeException(nameof(filter.Page), "Page must be greater than or equal to 1.");
        if (filter.PageSize < 1 || filter.PageSize > 100)
            throw new ArgumentOutOfRangeException(nameof(filter.PageSize), "PageSize must be between 1 and 100.");

        var total = await query.CountAsync();
        long offset = ((long)filter.Page - 1L) * filter.PageSize;
        if (offset >= total || offset > int.MaxValue)
            return (total, new List<Car>());

        var items = await query
            .Skip((int)offset)
            .Take(filter.PageSize)
            .ToListAsync();

        return (total, items);
    }

    public async Task<List<Car>> GetAvailableCarsForAiAsync(bool includeReserved, int? sellerId = null)
    {
        var query = _context.Cars.Include(c => c.Images).AsQueryable();
        if (sellerId.HasValue)
        {
            query = query.Where(c => c.SellerId == sellerId.Value);
        }
        else if (includeReserved)
        {
            query = query.Where(c => c.Status == "Available" || c.Status == "Reserved");
        }
        else
        {
            query = query.Where(c => c.Status == "Available");
        }
        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public Task<Car?> GetCarByIdAsync(int id) =>
        _context.Cars
            .Include(c => c.Images)
            .Include(c => c.Reviews)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<List<Car>> GetCarsByIdsAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return new List<Car>();
        var distinct = ids.Distinct().ToList();
        return await _context.Cars
            .Include(c => c.Images)
            .Where(c => distinct.Contains(c.Id))
            .ToListAsync();
    }

    public Task<List<Car>> GetSellerListingsAsync(int sellerId) =>
        _context.Cars
            .Include(c => c.Images)
            .Where(c => c.SellerId == sellerId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

    public async Task<List<Car>> GetAdminListingsAsync(string? status)
    {
        var query = _context.Cars.Include(c => c.Images).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            var s = status.ToLower().Trim();
            query = query.Where(c => c.Status.ToLower() == s);
        }
        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task AddCarAsync(Car car)
    {
        _context.Cars.Add(car);
        await _context.SaveChangesAsync();
    }

    public async Task ReplaceCarImagesAsync(Car car, List<string> imageUrls)
    {
        _context.CarImages.RemoveRange(car.Images);
        for (int i = 0; i < imageUrls.Count; i++)
        {
            car.Images.Add(new CarImage { ImageUrl = imageUrls[i], IsPrimary = i == 0 });
        }
        await _context.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _context.SaveChangesAsync();

    public async Task DeleteCarAsync(Car car)
    {
        _context.Cars.Remove(car);
        await _context.SaveChangesAsync();
    }

    public Task<bool> HasActiveBookingAsync(int buyerId, int carId) =>
        _context.Bookings.AnyAsync(b =>
            b.BuyerId == buyerId && b.CarId == carId &&
            (b.BookingStatus == "Pending" || b.BookingStatus == "Approved" || b.BookingStatus == "Completed"));

    public async Task AddBookingAsync(Booking booking)
    {
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();
    }

    public Task<Booking?> GetBookingByIdAsync(int id) =>
        _context.Bookings
            .Include(b => b.Car).ThenInclude(c => c!.Images)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<List<Booking>> GetBookingsByIdsAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return new List<Booking>();
        var distinct = ids.Distinct().ToList();
        return await _context.Bookings
            .Include(b => b.Car).ThenInclude(c => c!.Images)
            .Where(b => distinct.Contains(b.Id))
            .ToListAsync();
    }

    public Task<List<Booking>> GetBuyerBookingsAsync(int buyerId) =>
        _context.Bookings
            .Include(b => b.Car).ThenInclude(c => c!.Images)
            .Where(b => b.BuyerId == buyerId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();

    public Task<List<Booking>> GetSellerBookingsAsync(int sellerId) =>
        _context.Bookings
            .Include(b => b.Car).ThenInclude(c => c!.Images)
            .Where(b => b.Car != null && b.Car.SellerId == sellerId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();

    public async Task AddReviewAsync(Review review)
    {
        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
    }

    public Task<List<Review>> GetSellerReviewsAsync(int sellerId) =>
        _context.Reviews
            .Include(r => r.Car)
            .Where(r => r.SellerId == sellerId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

    public Task<bool> HasActiveReportAsync(int reporterId, string targetType, int targetId) =>
        _context.Reports.AnyAsync(r =>
            r.ReporterId == reporterId &&
            r.TargetType == targetType &&
            r.TargetId == targetId &&
            r.Status == "Active");

    public async Task AddReportAsync(Report report)
    {
        _context.Reports.Add(report);
        await _context.SaveChangesAsync();
    }

    public Task<List<Report>> GetAllReportsAsync() =>
        _context.Reports.OrderByDescending(r => r.CreatedAt).ToListAsync();

    public Task<Report?> GetReportByIdAsync(int id) =>
        _context.Reports.FirstOrDefaultAsync(r => r.Id == id);

    public async Task<(int ActiveListings, int PendingListings, int PendingReports, int PendingClearances)> GetStatsAsync()
    {
        var active = await _context.Cars.CountAsync(c => c.Status == "Available" || c.Status == "Reserved");
        var pending = await _context.Cars.CountAsync(c => c.Status == "Pending");
        var reports = await _context.Reports.CountAsync(r => r.Status == "Active");
        var clearances = await _context.Bookings.CountAsync(b => b.BookingStatus == "Pending" || b.BookingStatus == "Approved");
        return (active, pending, reports, clearances);
    }
}
