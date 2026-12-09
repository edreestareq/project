using Car_Service.BL.DTOs;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Interfaces;

public interface ICarRepository
{
    Task<(int Total, List<Car> Items)> GetMarketplaceCarsAsync(CarFilterDto filter);
    Task<List<Car>> GetAvailableCarsForAiAsync(bool includeReserved, int? sellerId = null);
    Task<Car?> GetCarByIdAsync(int id);
    Task<List<Car>> GetCarsByIdsAsync(List<int> ids);
    Task<List<Car>> GetSellerListingsAsync(int sellerId);
    Task<List<Car>> GetAdminListingsAsync(string? status);
    Task AddCarAsync(Car car);
    Task ReplaceCarImagesAsync(Car car, List<string> imageUrls);
    Task SaveChangesAsync();
    Task DeleteCarAsync(Car car);

    // Bookings
    Task<bool> HasActiveBookingAsync(int buyerId, int carId);
    Task AddBookingAsync(Booking booking);
    Task<Booking?> GetBookingByIdAsync(int id);
    Task<List<Booking>> GetBookingsByIdsAsync(List<int> ids);
    Task<List<Booking>> GetBuyerBookingsAsync(int buyerId);
    Task<List<Booking>> GetSellerBookingsAsync(int sellerId);

    // Reviews
    Task AddReviewAsync(Review review);
    Task<List<Review>> GetSellerReviewsAsync(int sellerId);

    // Reports
    Task<bool> HasActiveReportAsync(int reporterId, string targetType, int targetId);
    Task AddReportAsync(Report report);
    Task<List<Report>> GetAllReportsAsync();
    Task<Report?> GetReportByIdAsync(int id);

    // Stats
    Task<(int ActiveListings, int PendingListings, int PendingReports, int PendingClearances)> GetStatsAsync();
}
