using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Car_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    public ReportsController(IReportService reportService) => _reportService = reportService;

    [HttpPost]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportDto dto, [FromQuery] int reporterId)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var res = await _reportService.CreateReportAsync(dto, reporterId);
        return StatusCode(res.StatusCode, res.Data);
    }
}
