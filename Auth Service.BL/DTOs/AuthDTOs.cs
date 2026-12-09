using System.ComponentModel.DataAnnotations;

namespace Auth_Service.BL.DTOs;

public class RegisterDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = "Buyer";
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AdminLoginDto
{
    [Required]
    public string AdminIdOrEmail { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
    public string? TwoFactorCode { get; set; }
}

public class Verify2FaRequest
{
    public string TempToken { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class GoogleLoginDto
{
    [Required]
    public string IdToken { get; set; } = string.Empty;
    public string Role { get; set; } = "Buyer";
}

public class ForgotPasswordDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string TokenOrCode { get; set; } = string.Empty;
    [Required, MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Token { get; set; }
    public UserDto? User { get; set; }
    public bool Requires2FA { get; set; } = false;
    public string? TempToken { get; set; }
}

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; }
    public string? ProfilePicture { get; set; }
}

public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveListings { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingReports { get; set; }
    public int PendingListingApprovals { get; set; }
    public double SuccessRate { get; set; }
    public int PendingClearances { get; set; }
    public List<RecentActivityItemDto> RecentActivity { get; set; } = new();
}

public class RecentActivityItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public string Type { get; set; } = "info";
}

public class CreateAdminLogDto
{
    public string ActionType { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}

public class CarInternalStatsDto
{
    public int ActiveListings { get; set; }
    public int PendingListings { get; set; }
    public int PendingReports { get; set; }
    public int PendingClearances { get; set; }
}

public class PaymentInternalStatsDto
{
    public int TotalPaymentsCount { get; set; }
    public int SuccessfulPaymentsCount { get; set; }
    public decimal TotalRevenue { get; set; }
}
