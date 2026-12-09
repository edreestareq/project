using Auth_Service.BL.Common;
using Auth_Service.BL.DTOs;
using Auth_Service.Domain.Entities;

namespace Auth_Service.BL.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> AdminLoginAsync(AdminLoginDto dto);
    Task<AuthResponseDto> VerifyAdmin2FaAsync(string tempToken, string code);
    Task<AuthResponseDto> GoogleLoginAsync(GoogleLoginDto dto);
    Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordDto dto);
    Task<UserDto?> GetUserByIdAsync(int id);
    Task<List<UserDto>> GetUsersByIdsAsync(List<int> ids);

    // Admin management owned by Auth Service
    Task<ServiceResult> GetDashboardStatsAsync();
    Task<ServiceResult> GetUsersAsync(string? search, string? role, string? status);
    Task<ServiceResult> ToggleUserStatusAsync(int id);
    Task<ServiceResult> SuspendUserInternalAsync(int id);
    Task<ServiceResult> VerifySellerAsync(int id);
    Task<ServiceResult> GetSettingsAsync();
    Task<ServiceResult> UpdateSettingsAsync(PlatformSettings newSettings);
    Task<ServiceResult> AppendAdminLogAsync(CreateAdminLogDto dto);
}
