using Car_Service.BL.Common;
using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Services;

public class BookingService : IBookingService
{
    private readonly ICarRepository _repo;
    private readonly IServiceIntegrationClient _integration;
    private readonly TimeProvider _clock;
    private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();

    public BookingService(
        ICarRepository repo,
        IServiceIntegrationClient integration,
        TimeProvider? timeProvider = null)
    {
        _repo = repo;
        _integration = integration;
        _clock = timeProvider ?? TimeProvider.System;
    }

    private static TimeZoneInfo ResolveBusinessTimeZone()
    {
        foreach (var id in new[] { "Asia/Amman", "Jordan Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch
            {
                // try next timezone identifier
            }
        }
        return TimeZoneInfo.CreateCustomTimeZone("JordanStandardTimeFallback", TimeSpan.FromHours(3), "Jordan Time", "Jordan Time");
    }

    private static DateTime NormalizeToUtc(DateTime input)
    {
        return input.Kind switch
        {
            DateTimeKind.Utc => input,
            DateTimeKind.Local => input.ToUniversalTime(),
            _ => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(input, DateTimeKind.Unspecified), BusinessTimeZone)
        };
    }

    private async Task HydrateBookingsAsync(List<Booking> bookings)
    {
        if (bookings.Count == 0) return;

        var userIds = bookings.Select(b => b.BuyerId)
            .Concat(bookings.Where(b => b.Car != null).Select(b => b.Car!.SellerId))
            .Distinct();

        var users = await _integration.GetUsersMapAsync(userIds);
        var payments = await _integration.GetPaymentsByBookingsAsync(bookings.Select(b => b.Id));

        foreach (var b in bookings)
        {
            if (users.TryGetValue(b.BuyerId, out var buyer)) b.Buyer = buyer;
            if (b.Car != null && users.TryGetValue(b.Car.SellerId, out var seller)) b.Car.Seller = seller;
            if (payments.TryGetValue(b.Id, out var pay)) b.Payment = pay;
        }
    }

    public async Task<ServiceResult> CreateBookingAsync(BookingCreateDto dto, int buyerId)
    {
        var buyer = await _integration.GetUserAsync(buyerId);
        if (buyer == null) return ServiceResult.Unauthorized("Valid buyer account required.");
        if (buyer.Role != "Buyer") return ServiceResult.Forbidden("Only Buyer accounts can book or purchase vehicles.");
        if (!buyer.IsActive) return ServiceResult.Forbidden("Your account is suspended.");

        if (dto.OfferAmount < 0)
            return ServiceResult.BadRequest("Offer amount cannot be negative.");

        var nowUtc = _clock.GetUtcNow().UtcDateTime;
        DateTime scheduledHandoverUtc;
        if (dto.ScheduledHandoverDate.HasValue)
        {
            scheduledHandoverUtc = NormalizeToUtc(dto.ScheduledHandoverDate.Value);
            var handoverBusinessTime = TimeZoneInfo.ConvertTimeFromUtc(scheduledHandoverUtc, BusinessTimeZone);
            var nowBusinessTime = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, BusinessTimeZone);
            if (handoverBusinessTime < nowBusinessTime)
            {
                return ServiceResult.BadRequest("Scheduled handover date cannot be in the past.");
            }
        }
        else
        {
            scheduledHandoverUtc = nowUtc.AddDays(3);
        }

        var car = await _repo.GetCarByIdAsync(dto.CarId);
        if (car == null) return ServiceResult.NotFound("Vehicle not found.");
        if (car.Status != "Available") return ServiceResult.BadRequest("Vehicle is no longer available for booking.");

        if (await _repo.HasActiveBookingAsync(buyerId, dto.CarId))
            return ServiceResult.BadRequest("لديك حجز قائم بالفعل لهذه المركبة.");

        var isInstant = dto.IsInstantPurchase;
        var booking = new Booking
        {
            BuyerId = buyerId,
            CarId = dto.CarId,
            BookingDate = nowUtc,
            ScheduledHandoverDate = scheduledHandoverUtc,
            ScheduledTimeSlot = dto.ScheduledTimeSlot,
            DeliveryLocation = dto.DeliveryLocation,
            OfferAmount = dto.OfferAmount > 0 ? dto.OfferAmount : car.Price,
            PurchaseMode = isInstant ? "Instant" : "Standard",
            BookingStatus = isInstant ? "Approved" : "Pending",
            Notes = dto.Notes
        };

        await _repo.AddBookingAsync(booking);

        await _integration.SendNotificationAsync(
            car.SellerId,
            "New Booking Request Received",
            $"{buyer.FullName} submitted a booking request for your {car.Year} {car.Brand} {car.Model}.",
            "Booking");

        return ServiceResult.Ok(new { success = true, bookingId = booking.Id, booking });
    }

    public async Task<ServiceResult> GetMyBookingsAsync(int buyerId)
    {
        var bookings = await _repo.GetBuyerBookingsAsync(buyerId);
        await HydrateBookingsAsync(bookings);
        return ServiceResult.Ok(bookings);
    }

    public async Task<ServiceResult> GetSellerBookingsAsync(int sellerId)
    {
        var bookings = await _repo.GetSellerBookingsAsync(sellerId);
        await HydrateBookingsAsync(bookings);
        return ServiceResult.Ok(bookings);
    }

    public async Task<ServiceResult> UpdateBookingStatusAsync(int id, BookingStatusUpdateDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Status))
            return ServiceResult.BadRequest("Booking status is required.");

        var rawStatus = dto.Status.Trim();
        string targetStatus;
        if (string.Equals(rawStatus, "Approved", StringComparison.Ordinal))
        {
            targetStatus = "Approved";
        }
        else if (string.Equals(rawStatus, "Cancelled", StringComparison.Ordinal) ||
                 string.Equals(rawStatus, "Declined", StringComparison.Ordinal))
        {
            targetStatus = "Cancelled";
        }
        else
        {
            return ServiceResult.BadRequest($"Unsupported booking status '{rawStatus}'. Allowed values: Approved, Cancelled, Declined.");
        }

        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");

        var currentStatus = booking.BookingStatus;
        if (currentStatus == "Completed" || currentStatus == "Cancelled")
        {
            return ServiceResult.Conflict($"Cannot change booking status from '{currentStatus}' to '{targetStatus}'.");
        }

        if (currentStatus == "Approved" && targetStatus == "Approved")
        {
            return ServiceResult.Conflict("Booking is already in Approved status.");
        }

        if (currentStatus != "Pending" && !(currentStatus == "Approved" && targetStatus == "Cancelled"))
        {
            return ServiceResult.Conflict($"Transition from '{currentStatus}' to '{targetStatus}' is not permitted.");
        }

        booking.BookingStatus = targetStatus;

        if (targetStatus == "Approved")
        {
            await _integration.SendNotificationAsync(
                booking.BuyerId,
                "Booking Approved!",
                $"Your reservation for {booking.Car?.Brand} {booking.Car?.Model} has been approved by the seller. You can now complete checkout.",
                "Booking");
        }
        else
        {
            if (booking.Car != null && booking.Car.Status == "Reserved")
                booking.Car.Status = "Available";

            await _integration.SendNotificationAsync(
                booking.BuyerId,
                "Booking Status Update",
                $"Your booking request #{booking.Id} was not accepted: {dto.Reason ?? "Seller unavailable."}",
                "Booking");
        }

        await _repo.SaveChangesAsync();
        return ServiceResult.Ok(new { success = true, bookingStatus = booking.BookingStatus });
    }

    public async Task<ServiceResult> GetInvoiceAsync(int id, int? requesterId = null, string? requesterRole = null)
    {
        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");

        // A buyer may only read invoices / receipts of their own bookings
        if (string.Equals(requesterRole, "Buyer", StringComparison.OrdinalIgnoreCase) && booking.BuyerId != requesterId)
            return ServiceResult.Forbidden("You are not authorized to view this receipt.");

        await HydrateBookingsAsync(new List<Booking> { booking });

        var subtotal = booking.OfferAmount > 0 ? booking.OfferAmount : (booking.Car?.Price ?? 0);
        var processingFee = 450.00m;
        var taxes = Math.Round(subtotal * 0.06m, 2, MidpointRounding.AwayFromZero);
        var total = subtotal + processingFee + taxes;

        // Once paid, the invoice must mirror the recorded payment exactly (single source of truth)
        if (booking.Payment != null && booking.Payment.PaymentStatus == "Successful")
        {
            total = booking.Payment.Amount;
            taxes = Math.Round(total - subtotal - processingFee, 2, MidpointRounding.AwayFromZero);
        }

        return ServiceResult.Ok(new
        {
            BookingId = booking.Id,
            InvoiceNumber = $"INV-KJ-{booking.Id:D5}",
            PaymentDate = booking.Payment?.TransactionDate.ToString("yyyy-MM-dd HH:mm 'UTC'"),
            OrderCode = $"#KJ-{booking.Id + 88400}",
            IssueDate = booking.BookingDate.ToString("MMMM dd, yyyy"),
            BuyerName = booking.Buyer?.FullName,
            BuyerEmail = booking.Buyer?.Email,
            BuyerPhone = booking.Buyer?.PhoneNumber,
            SellerName = booking.Car?.Seller?.FullName,
            Vehicle = $"{booking.Car?.Year} {booking.Car?.Brand} {booking.Car?.Model}",
            Vin = $"KJ-{booking.CarId * 9874}-AMMAN",
            Subtotal = subtotal,
            ProcessingFee = processingFee,
            DeliveryHandover = "Included",
            Taxes = taxes,
            TotalAmount = total,
            Status = booking.BookingStatus,
            HandoverDate = booking.ScheduledHandoverDate?.ToString("MMMM dd, yyyy") ?? "Pending Schedule",
            HandoverTimeSlot = booking.ScheduledTimeSlot ?? "09:00 AM",
            Location = booking.DeliveryLocation ?? "KARAJAK Delivery Center - Amman",
            PaymentMethod = booking.Payment?.PaymentMethod ?? "Pending Payment",
            TransactionCode = booking.Payment?.TransactionCode ?? "N/A"
        });
    }

    public async Task<ServiceResult> GetInternalBookingAsync(int id)
    {
        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");
        await HydrateBookingsAsync(new List<Booking> { booking });
        return ServiceResult.Ok(booking);
    }

    public async Task<ServiceResult> GetInternalBookingsBatchAsync(List<int> ids)
    {
        var bookings = await _repo.GetBookingsByIdsAsync(ids);
        var userIds = bookings.Select(b => b.BuyerId)
            .Concat(bookings.Where(b => b.Car != null).Select(b => b.Car!.SellerId))
            .Distinct();
        var users = await _integration.GetUsersMapAsync(userIds);
        foreach (var b in bookings)
        {
            if (users.TryGetValue(b.BuyerId, out var buyer)) b.Buyer = buyer;
            if (b.Car != null && users.TryGetValue(b.Car.SellerId, out var seller)) b.Car.Seller = seller;
        }
        return ServiceResult.Ok(bookings);
    }

    public async Task<ServiceResult> CompleteBookingPaymentInternalAsync(int id)
    {
        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");

        if (booking.BookingStatus == "Completed")
        {
            if (booking.Car != null && booking.Car.Status != "Sold")
            {
                booking.Car.Status = "Sold";
                await _repo.SaveChangesAsync();
            }
            return ServiceResult.Ok(new { success = true, idempotent = true });
        }

        if (booking.BookingStatus == "Cancelled")
            return ServiceResult.Conflict("Cannot complete payment for a cancelled booking.");

        if (booking.BookingStatus != "Approved" && !string.Equals(booking.PurchaseMode, "Instant", StringComparison.OrdinalIgnoreCase))
            return ServiceResult.Conflict("Booking must be approved before completing payment.");

        if (booking.Car != null && booking.Car.Status == "Sold")
            return ServiceResult.Conflict("Vehicle has already been sold.");

        booking.BookingStatus = "Completed";
        if (booking.Car != null)
            booking.Car.Status = "Sold";

        await _repo.SaveChangesAsync();
        return ServiceResult.Ok(new { success = true, idempotent = false });
    }
}
