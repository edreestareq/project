using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Car_Service.API.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminCarModerationController : ControllerBase
{
    private readonly ICarService _carService;
    private readonly IReportService _reportService;

    public AdminCarModerationController(ICarService carService, IReportService reportService)
    {
        _carService = carService;
        _reportService = reportService;
    }

    [HttpGet("listings")]
    public async Task<IActionResult> GetListings([FromQuery] string? status)
    {
        var res = await _carService.GetAdminListingsAsync(status);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("listings/{id:int}/moderate")]
    public async Task<IActionResult> ModerateListing(int id, [FromBody] ListingModerationDto dto)
    {
        var res = await _carService.ModerateListingAsync(id, dto);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports()
    {
        var res = await _reportService.GetAdminReportsAsync();
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("reports/{id:int}/action")]
    public async Task<IActionResult> ActionReport(int id, [FromBody] ReportActionDto dto)
    {
        var res = await _reportService.ActionReportAsync(id, dto);
        return StatusCode(res.StatusCode, res.Data);
    }
}
