using Car_Service.BL.Common;
using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Services;

public class BookingService : IBookingService
{
    private readonly ICarRepository _repo;
    private readonly IServiceIntegrationClient _integration;

    public BookingService(ICarRepository repo, IServiceIntegrationClient integration)
    {
        _repo = repo;
        _integration = integration;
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

        var car = await _repo.GetCarByIdAsync(dto.CarId);
        if (car == null) return ServiceResult.NotFound("Vehicle not found.");
        if (car.Status != "Available") return ServiceResult.BadRequest("Vehicle is no longer available for booking.");

        if (await _repo.HasActiveBookingAsync(buyerId, dto.CarId))
            return ServiceResult.BadRequest("لديك حجز قائم بالفعل لهذه المركبة.");

        var booking = new Booking
        {
            BuyerId = buyerId,
            CarId = dto.CarId,
            BookingDate = DateTime.UtcNow,
            ScheduledHandoverDate = dto.ScheduledHandoverDate,
            ScheduledTimeSlot = dto.ScheduledTimeSlot,
            DeliveryLocation = dto.DeliveryLocation,
            OfferAmount = dto.OfferAmount > 0 ? dto.OfferAmount : car.Price,
            BookingStatus = "Pending",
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
        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");

        booking.BookingStatus = dto.Status;

        if (dto.Status == "Approved")
        {
            booking.BookingStatus = "Approved";
            await _integration.SendNotificationAsync(
                booking.BuyerId,
                "Booking Approved!",
                $"Your reservation for {booking.Car?.Brand} {booking.Car?.Model} has been approved by the seller. You can now complete checkout.",
                "Booking");
        }
        else if (dto.Status == "Cancelled" || dto.Status == "Declined")
        {
            booking.BookingStatus = "Cancelled";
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

    public async Task<ServiceResult> GetInvoiceAsync(int id)
    {
        var booking = await _repo.GetBookingByIdAsync(id);
        if (booking == null) return ServiceResult.NotFound("Booking not found.");

        await HydrateBookingsAsync(new List<Booking> { booking });

        var subtotal = booking.OfferAmount > 0 ? booking.OfferAmount : (booking.Car?.Price ?? 0);
        var processingFee = 450.00m;
        var taxes = Math.Round(subtotal * 0.06m, 2);
        var total = subtotal + processingFee + taxes;

        return ServiceResult.Ok(new
        {
            InvoiceNumber = $"INV-KJ-{booking.Id:D5}",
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

        booking.BookingStatus = "Completed";
        if (booking.Car != null)
            booking.Car.Status = "Sold";

        await _repo.SaveChangesAsync();
        return ServiceResult.Ok(new { success = true });
    }
}
