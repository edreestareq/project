using Microsoft.AspNetCore.Mvc;
using Payment_Service.BL.Interfaces;

namespace Payment_Service.API.Controllers;

[ApiController]
[Route("api/admin/transactions")]
public class AdminPaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    public AdminPaymentsController(IPaymentService paymentService) => _paymentService = paymentService;

    [HttpGet]
    public async Task<IActionResult> GetTransactions([FromQuery] string? status)
    {
        var res = await _paymentService.GetTransactionsAsync(status);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("export-csv")]
    public async Task<IActionResult> ExportTransactionsCsv()
    {
        var bytes = await _paymentService.ExportTransactionsCsvAsync();
        return File(bytes, "text/csv", "karajak_financial_log.csv");
    }
}
