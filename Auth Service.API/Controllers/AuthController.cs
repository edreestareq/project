using Auth_Service.BL.DTOs;
using Auth_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Auth_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _config;

    public AuthController(IAuthService authService, IConfiguration config)
    {
        _authService = authService;
        _config = config;
    }

    [HttpGet("google-config")]
    public IActionResult GetGoogleConfig()
    {
        var clientId = _config["Google:ClientId"] ?? string.Empty;
        return Ok(new { configured = !string.IsNullOrWhiteSpace(clientId), clientId });
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _authService.GoogleLoginAsync(dto);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _authService.RegisterAsync(dto);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _authService.LoginAsync(dto);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("admin-login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = await _authService.AdminLoginAsync(dto);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("verify-2fa")]
    public async Task<IActionResult> Verify2Fa([FromBody] Verify2FaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TempToken) || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest(new { success = false, message = "Temp token and 2FA code are required." });

        var result = await _authService.VerifyAdmin2FaAsync(request.TempToken, request.Code);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto) =>
        Ok(await _authService.ForgotPasswordAsync(dto));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        var result = await _authService.ResetPasswordAsync(dto);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("quick-login/{role}")]
    public async Task<IActionResult> QuickLogin(string role)
    {
        var (email, password) = role.ToLower() switch
        {
            "admin" => ("admin@karajak.ai", "Admin123!"),
            "seller" => ("seller@karajak.ai", "Seller123!"),
            _ => ("buyer@karajak.ai", "Buyer123!")
        };
        return Ok(await _authService.LoginAsync(new LoginDto { Email = email, Password = password }));
    }

    // Internal microservice endpoints for user hydration
    [HttpGet("internal/users/{id:int}")]
    public async Task<IActionResult> GetUserByIdInternal(int id)
    {
        var user = await _authService.GetUserByIdAsync(id);
        return user != null ? Ok(user) : NotFound();
    }

    [HttpPost("internal/users/batch")]
    public async Task<IActionResult> GetUsersBatchInternal([FromBody] List<int> ids) =>
        Ok(await _authService.GetUsersByIdsAsync(ids));
}
