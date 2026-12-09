using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Payment_Service.BL.Common;
using Payment_Service.BL.DTOs;
using Payment_Service.BL.Interfaces;
using Payment_Service.Domain.Common;
using Payment_Service.Domain.Entities;

namespace Payment_Service.BL.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _repo;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IPaymentRepository repo,
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<PaymentService> logger)
    {
        _repo = repo;
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    private string CarBase => _config["ServiceUrls:CarService"] ?? "http://localhost:7001";
    private string NotificationBase => _config["ServiceUrls:NotificationService"] ?? "http://localhost:7004";

    public async Task<ServiceResult> CheckoutAsync(CheckoutDto dto)
    {
        var client = _httpFactory.CreateClient();
        var bookingResp = await client.GetAsync($"{CarBase}/api/bookings/internal/{dto.BookingId}");
        if (!bookingResp.IsSuccessStatusCode)
            return ServiceResult.NotFound("Booking not found.");

        var booking = await bookingResp.Content.ReadFromJsonAsync<BookingRef>();
        if (booking == null)
            return ServiceResult.NotFound("Booking not found.");

        if (booking.Buyer == null || booking.Buyer.Role != "Buyer")
            return ServiceResult.Forbidden("Only Buyer accounts can complete vehicle payments.");

        if (booking.BookingStatus == "Completed")
            return ServiceResult.BadRequest("تم دفع قيمة هذا الحجز مسبقاً.");

        if (booking.BookingStatus == "Cancelled")
            return ServiceResult.BadRequest("لا يمكن إتمام الدفع لحجز ملغى.");

        var car = booking.Car;
        if (car == null)
            return ServiceResult.BadRequest("Associated vehicle not found.");

        if (car.Status == "Sold")
            return ServiceResult.BadRequest("هذه المركبة مباعة بالفعل.");

        var existing = await _repo.GetByBookingIdAsync(booking.Id);
        if (existing != null && existing.PaymentStatus == "Successful")
            return ServiceResult.BadRequest("تم دفع قيمة هذا الحجز مسبقاً.");

        var totalAmount = (booking.OfferAmount > 0 ? booking.OfferAmount : car.Price) + 450.00m;
        var txnCode = $"TXN-{Guid.NewGuid().ToString("N")[..10].ToUpper()}";

        var payment = existing ?? new Payment { BookingId = booking.Id, BuyerId = booking.BuyerId };
        payment.Amount = totalAmount;
        payment.PaymentMethod = dto.PaymentMethod ?? "Credit Card";
        payment.PaymentStatus = "Successful";
        payment.TransactionCode = txnCode;
        payment.TransactionDate = DateTime.UtcNow;
        payment.ReceiptUrl = $"/api/bookings/{booking.Id}/invoice";

        await _repo.AddOrUpdateAsync(payment);

        await client.PatchAsync($"{CarBase}/api/bookings/internal/{booking.Id}/complete-payment", null);

        try
        {
            await client.PostAsJsonAsync($"{NotificationBase}/api/notifications/internal", new
            {
                userId = booking.BuyerId,
                title = "Payment Successful!",
                content = $"Your payment of {totalAmount:C2} for {car.Year} {car.Brand} {car.Model} was processed successfully (Ref: {txnCode}).",
                type = "Payment"
            });

            await client.PostAsJsonAsync($"{NotificationBase}/api/notifications/internal", new
            {
                userId = car.SellerId,
                title = "Vehicle Sold & Payment Received!",
                content = $"{booking.Buyer.FullName} completed full payment for {car.Year} {car.Brand} {car.Model}. Funds will be transferred according to your payout settings.",
                type = "Payment"
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification dispatch failed after checkout");
        }

        return ServiceResult.Ok(new
        {
            success = true,
            transactionCode = txnCode,
            totalAmount,
            paymentMethod = payment.PaymentMethod,
            bookingId = booking.Id,
            receiptUrl = payment.ReceiptUrl,
            message = "Payment completed successfully! Vehicle handover confirmed."
        });
    }

    private async Task HydratePaymentsAsync(List<Payment> payments)
    {
        if (payments.Count == 0) return;
        try
        {
            var client = _httpFactory.CreateClient();
            var ids = payments.Select(p => p.BookingId).Distinct().ToList();
            var resp = await client.PostAsJsonAsync($"{CarBase}/api/bookings/internal/batch", ids);
            if (!resp.IsSuccessStatusCode) return;

            var bookings = await resp.Content.ReadFromJsonAsync<List<BookingRef>>() ?? new();
            var map = bookings.ToDictionary(b => b.Id, b => b);
            foreach (var p in payments)
            {
                if (map.TryGetValue(p.BookingId, out var bk)) p.Booking = bk;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not hydrate bookings for payment transactions");
        }
    }

    public async Task<ServiceResult> GetTransactionsAsync(string? status)
    {
        var txns = await _repo.GetAllFilteredAsync(status);
        await HydratePaymentsAsync(txns);
        return ServiceResult.Ok(txns);
    }

    public async Task<byte[]> ExportTransactionsCsvAsync()
    {
        var payments = await _repo.GetAllFilteredAsync(null);
        await HydratePaymentsAsync(payments);

        var sb = new StringBuilder();
        sb.AppendLine("TransactionID,Date,Vehicle,Buyer,Amount,Status,PaymentMethod");

        foreach (var p in payments)
        {
            var carTitle = p.Booking?.Car != null ? $"{p.Booking.Car.Year} {p.Booking.Car.Brand} {p.Booking.Car.Model}" : "N/A";
            var buyerName = p.Booking?.Buyer?.FullName ?? "N/A";
            sb.AppendLine($"{p.TransactionCode},{p.TransactionDate:yyyy-MM-dd HH:mm},{carTitle},{buyerName},{p.Amount},{p.PaymentStatus},{p.PaymentMethod}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<ServiceResult> GetByBookingsInternalAsync(List<int> bookingIds)
    {
        var list = await _repo.GetByBookingIdsAsync(bookingIds);
        return ServiceResult.Ok(list);
    }

    public async Task<ServiceResult> GetInternalStatsAsync()
    {
        var (total, success, revenue) = await _repo.GetStatsAsync();
        return ServiceResult.Ok(new
        {
            totalPaymentsCount = total,
            successfulPaymentsCount = success,
            totalRevenue = revenue
        });
    }
}
