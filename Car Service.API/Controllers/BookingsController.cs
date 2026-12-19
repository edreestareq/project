using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Car_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;
    public BookingsController(IBookingService bookingService) => _bookingService = bookingService;

    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] BookingCreateDto dto, [FromQuery] int buyerId)
    {
        var res = await _bookingService.CreateBookingAsync(dto, buyerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings([FromQuery] int buyerId)
    {
        var res = await _bookingService.GetMyBookingsAsync(buyerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("seller")]
    public async Task<IActionResult> GetSellerBookings([FromQuery] int sellerId)
    {
        var res = await _bookingService.GetSellerBookingsAsync(sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateBookingStatus(int id, [FromBody] BookingStatusUpdateDto dto)
    {
        var res = await _bookingService.UpdateBookingStatusAsync(id, dto);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("{id:int}/invoice")]
    public async Task<IActionResult> GetInvoice(int id)
    {
        int? requesterId = int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : null;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var res = await _bookingService.GetInvoiceAsync(id, requesterId, role);
        return StatusCode(res.StatusCode, res.Data);
    }

    // Internal endpoints for Payment Service
    [HttpGet("internal/{id:int}")]
    public async Task<IActionResult> GetInternalBooking(int id)
    {
        var res = await _bookingService.GetInternalBookingAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("internal/batch")]
    public async Task<IActionResult> GetInternalBatch([FromBody] List<int> ids)
    {
        var res = await _bookingService.GetInternalBookingsBatchAsync(ids);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("internal/{id:int}/complete-payment")]
    public async Task<IActionResult> CompletePaymentInternal(int id)
    {
        var res = await _bookingService.CompleteBookingPaymentInternalAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }
}
