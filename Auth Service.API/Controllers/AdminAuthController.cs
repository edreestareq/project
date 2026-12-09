using Auth_Service.BL.DTOs;
using Auth_Service.BL.Interfaces;
using Auth_Service.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Auth_Service.API.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminAuthController : ControllerBase
{
    private readonly IAuthService _authService;
    public AdminAuthController(IAuthService authService) => _authService = authService;

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardStats()
    {
        var res = await _authService.GetDashboardStatsAsync();
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] string? search, [FromQuery] string? role, [FromQuery] string? status)
    {
        var res = await _authService.GetUsersAsync(search, role, status);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("users/{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleUserStatus(int id)
    {
        var res = await _authService.ToggleUserStatusAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("users/{id:int}/verify-seller")]
    public async Task<IActionResult> VerifySeller(int id)
    {
        var res = await _authService.VerifySellerAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
    {
        var res = await _authService.GetSettingsAsync();
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] PlatformSettings newSettings)
    {
        var res = await _authService.UpdateSettingsAsync(newSettings);
        return StatusCode(res.StatusCode, res.Data);
    }

    // Internal endpoints called by Car Service when moderating listings/reports
    [HttpPost("internal/logs")]
    public async Task<IActionResult> AppendAdminLog([FromBody] CreateAdminLogDto dto)
    {
        var res = await _authService.AppendAdminLogAsync(dto);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("internal/users/{id:int}/suspend")]
    public async Task<IActionResult> SuspendUserInternal(int id)
    {
        var res = await _authService.SuspendUserInternalAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }
}
