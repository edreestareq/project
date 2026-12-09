using Microsoft.AspNetCore.Mvc;
using Notification_Service.BL.DTOs;
using Notification_Service.BL.Interfaces;

namespace Notification_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;
    public NotificationsController(INotificationService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetNotifications([FromQuery] int userId)
    {
        var res = await _service.GetNotificationsAsync(userId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var res = await _service.MarkAsReadAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("mark-all-read")]
    public async Task<IActionResult> MarkAllRead([FromQuery] int userId)
    {
        var res = await _service.MarkAllReadAsync(userId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("internal")]
    public async Task<IActionResult> CreateInternal([FromBody] CreateNotificationDto dto)
    {
        var res = await _service.CreateNotificationAsync(dto);
        return StatusCode(res.StatusCode, res.Data);
    }
}
