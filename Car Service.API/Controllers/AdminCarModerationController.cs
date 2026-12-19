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

    [HttpGet("reports/export-csv")]
    public async Task<IActionResult> ExportReportsCsv()
    {
        if (User.Identity?.IsAuthenticated != true) return Unauthorized(new { message = "Authentication required." });
        if (!string.Equals(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value, "Admin", StringComparison.OrdinalIgnoreCase))
            return StatusCode(403, new { message = "Only administrators can export reports." });

        var res = await _reportService.GetAdminReportsAsync();
        if (res.StatusCode != 200 || res.Data is not IEnumerable<Car_Service.Domain.Entities.Report> reports)
            return StatusCode(res.StatusCode, res.Data);

        static string Csv(string? value)
        {
            var v = value ?? string.Empty;
            // Neutralize spreadsheet formula injection, then quote per RFC 4180
            if (v.Length > 0 && "=+-@\t\r".IndexOf(v[0]) >= 0) v = "'" + v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ReportID,TargetType,TargetID,Target,Reason,Priority,Status,Reporter,CreatedAt");
        foreach (var r in reports.OrderByDescending(x => x.CreatedAt))
        {
            sb.AppendLine(string.Join(",",
                r.Id,
                Csv(r.TargetType),
                r.TargetId,
                Csv(r.TargetTitle),
                Csv(r.Reason),
                Csv(r.Priority),
                Csv(r.Status),
                Csv(r.Reporter?.FullName),
                Csv(r.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")))); 
        }

        var bytes = new System.Text.UTF8Encoding(true).GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"karajak-reports-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpPatch("reports/{id:int}/action")]
    public async Task<IActionResult> ActionReport(int id, [FromBody] ReportActionDto dto)
    {
        var res = await _reportService.ActionReportAsync(id, dto);
        return StatusCode(res.StatusCode, res.Data);
    }
}
