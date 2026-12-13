using Microsoft.EntityFrameworkCore;
using Payment_Service.BL.Interfaces;
using Payment_Service.DAL.Context;
using Payment_Service.Domain.Entities;

namespace Payment_Service.DAL.Repositories.Implementation;

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext _context;
    public PaymentRepository(PaymentDbContext context) => _context = context;

    public Task<Payment?> GetByBookingIdAsync(int bookingId) =>
        _context.Payments.FirstOrDefaultAsync(p => p.BookingId == bookingId);

    public async Task<List<Payment>> GetByBookingIdsAsync(List<int> bookingIds)
    {
        if (bookingIds == null || bookingIds.Count == 0) return new List<Payment>();
        var distinct = bookingIds.Distinct().ToList();
        return await _context.Payments
            .Where(p => distinct.Contains(p.BookingId) && p.PaymentStatus == "Successful")
            .ToListAsync();
    }

    public async Task<List<Payment>> GetAllFilteredAsync(string? status)
    {
        var query = _context.Payments.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            var s = status.ToLower().Trim();
            query = query.Where(p => p.PaymentStatus.ToLower() == s);
        }
        return await query.OrderByDescending(p => p.TransactionDate).ToListAsync();
    }

    public async Task AddOrUpdateAsync(Payment payment)
    {
        if (payment.Id == 0) _context.Payments.Add(payment);
        else _context.Payments.Update(payment);
        await _context.SaveChangesAsync();
    }

    public async Task<(int TotalCount, int SuccessfulCount, decimal TotalRevenue)> GetStatsAsync()
    {
        var total = await _context.Payments.CountAsync();
        var successful = await _context.Payments.Where(p => p.PaymentStatus == "Successful").ToListAsync();
        return (total, successful.Count, successful.Sum(p => p.Amount));
    }
}
