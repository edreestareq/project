using Payment_Service.Domain.Entities;

namespace Payment_Service.BL.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> GetByBookingIdAsync(int bookingId);
    Task<List<Payment>> GetByBookingIdsAsync(List<int> bookingIds);
    Task<List<Payment>> GetAllFilteredAsync(string? status);
    Task AddOrUpdateAsync(Payment payment);
    Task<(int TotalCount, int SuccessfulCount, decimal TotalRevenue)> GetStatsAsync();
}
