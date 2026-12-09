using Microsoft.AspNetCore.Mvc;
using Payment_Service.BL.DTOs;
using Payment_Service.BL.Interfaces;

namespace Payment_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    public PaymentsController(IPaymentService paymentService) => _paymentService = paymentService;

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutDto dto)
    {
        var res = await _paymentService.CheckoutAsync(dto);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("internal/by-bookings")]
    public async Task<IActionResult> GetByBookingsInternal([FromBody] List<int> bookingIds)
    {
        var res = await _paymentService.GetByBookingsInternalAsync(bookingIds);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("internal/stats")]
    public async Task<IActionResult> GetStatsInternal()
    {
        var res = await _paymentService.GetInternalStatsAsync();
        return StatusCode(res.StatusCode, res.Data);
    }
}
