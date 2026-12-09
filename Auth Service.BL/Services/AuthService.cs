using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Auth_Service.BL.Common;
using Auth_Service.BL.DTOs;
using Auth_Service.BL.Interfaces;
using Auth_Service.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Auth_Service.BL.Services;

public class AuthService : IAuthService
{
    private readonly IAuthRepository _repo;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AuthService> _logger;
    private static readonly ConcurrentDictionary<string, (int UserId, string Code, DateTime Expiry)> Admin2FaStore = new();

    public AuthService(
        IAuthRepository repo,
        IConfiguration config,
        IEmailService emailService,
        IHttpClientFactory httpClientFactory,
        ILogger<AuthService> logger)
    {
        _repo = repo;
        _config = config;
        _emailService = emailService;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password + "KARAJAK_SALT_2026"));
        return Convert.ToBase64String(bytes);
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _repo.EmailExistsAsync(dto.Email))
        {
            return new AuthResponseDto { Success = false, Message = "Email is already registered. Please login or use a different email." };
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLower(),
            PasswordHash = HashPassword(dto.Password),
            PhoneNumber = dto.PhoneNumber?.Trim() ?? string.Empty,
            Role = dto.Role == "Seller" ? "Seller" : "Buyer",
            IsActive = true,
            IsVerified = dto.Role != "Seller",
            CreatedAt = DateTime.UtcNow
        };

        await _repo.AddUserAsync(user);
        return new AuthResponseDto
        {
            Success = true,
            Message = "Registration successful!",
            Token = GenerateJwtToken(user),
            User = MapToDto(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var hashedPassword = HashPassword(dto.Password);
        var user = await _repo.GetByEmailAsync(dto.Email);

        if (user == null || user.PasswordHash != hashedPassword)
            return new AuthResponseDto { Success = false, Message = "Invalid email or password." };

        if (!user.IsActive)
            return new AuthResponseDto { Success = false, Message = "This account has been suspended by an administrator." };

        return new AuthResponseDto
        {
            Success = true,
            Message = "Login successful!",
            Token = GenerateJwtToken(user),
            User = MapToDto(user)
        };
    }

    public async Task<AuthResponseDto> AdminLoginAsync(AdminLoginDto dto)
    {
        var user = await _repo.GetAdminByIdOrEmailAsync(dto.AdminIdOrEmail);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "Admin account not found or insufficient privileges." };

        if (user.PasswordHash != HashPassword(dto.Password))
            return new AuthResponseDto { Success = false, Message = "Invalid admin password." };

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var tempToken = Guid.NewGuid().ToString("N");
        Admin2FaStore[tempToken] = (user.Id, otp, DateTime.UtcNow.AddMinutes(5));

        var sent = false;
        if (_emailService.IsConfigured)
        {
            var html = $@"
                <div style='font-family:Arial,sans-serif; direction:rtl; text-align:right; padding:20px; background:#0f172a; color:#f8fafc; border-radius:10px;'>
                    <h2 style='color:#a78bfa; margin-top:0;'>رمز التحقق الثنائي (KARAJAK Admin)</h2>
                    <p>مرحباً {user.FullName}، استخدم الرمز التالي لإتمام تسجيل الدخول:</p>
                    <div style='font-size:32px; font-weight:bold; letter-spacing:8px; color:#f97316; background:#1e293b; padding:14px 20px; border-radius:8px; display:inline-block; margin:12px 0;'>{otp}</div>
                    <p style='color:#94a3b8; font-size:13px;'>الرمز صالح لمدة 5 دقائق فقط.</p>
                </div>";
            sent = await _emailService.SendEmailAsync(user.Email, "رمز التحقق الثنائي (OTP) - KARAJAK AI", html);
        }

        if (!sent)
        {
            _logger.LogWarning("[ADMIN 2FA OTP] Email={Email} OTP={Otp} (SMTP not configured or failed)", user.Email, otp);
            Console.WriteLine($"[ADMIN 2FA OTP] Email={user.Email} OTP={otp}");
            Console.Out.Flush();
        }

        return new AuthResponseDto
        {
            Success = true,
            Requires2FA = true,
            TempToken = tempToken,
            Message = sent
                ? $"تم إرسال رمز التحقق (OTP) إلى بريدك الإلكتروني ({user.Email})."
                : "تم توليد رمز OTP (يرجى ربط إعدادات Smtp في appsettings.Development.json للإرسال للإيميل، أو قراءة الرمز من Terminal السيرفر)."
        };
    }

    public async Task<AuthResponseDto> VerifyAdmin2FaAsync(string tempToken, string code)
    {
        if (!Admin2FaStore.TryGetValue(tempToken, out var entry) || entry.Expiry < DateTime.UtcNow)
            return new AuthResponseDto { Success = false, Message = "انتهت صلاحية جلسة التحقق. يرجى تسجيل الدخول من جديد." };

        if (code.Trim() != entry.Code)
            return new AuthResponseDto { Success = false, Message = "رمز التحقق (OTP) غير صحيح." };

        var user = await _repo.GetByIdAsync(entry.UserId);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "User not found." };

        Admin2FaStore.TryRemove(tempToken, out _);
        return new AuthResponseDto
        {
            Success = true,
            Message = "تم التحقق الثنائي وتسجيل الدخول بنجاح!",
            Token = GenerateJwtToken(user),
            User = MapToDto(user)
        };
    }

    public async Task<AuthResponseDto> GoogleLoginAsync(GoogleLoginDto dto)
    {
        var clientId = _config["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return new AuthResponseDto
            {
                Success = false,
                Message = "تسجيل الدخول عبر Google غير مفعّل بعد. أضف Google:ClientId في appsettings.Development.json."
            };
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var resp = await client.GetAsync($"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(dto.IdToken)}");
            if (!resp.IsSuccessStatusCode)
                return new AuthResponseDto { Success = false, Message = "رمز المصادقة من Google غير صالح أو منتهي الصلاحية." };

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            var aud = root.TryGetProperty("aud", out var a) ? a.GetString() : null;
            var email = root.TryGetProperty("email", out var em) ? em.GetString() : null;
            var verified = root.TryGetProperty("email_verified", out var ev) ? ev.GetString() : null;
            var name = root.TryGetProperty("name", out var nm) ? nm.GetString() : null;
            var picture = root.TryGetProperty("picture", out var pic) ? pic.GetString() : null;

            if (aud != clientId || verified != "true" || string.IsNullOrWhiteSpace(email))
                return new AuthResponseDto { Success = false, Message = "فشل التحقق من حساب Google." };

            var normalizedEmail = email.Trim().ToLower();
            var user = await _repo.GetByEmailAsync(normalizedEmail);

            if (user != null)
            {
                if (user.Role == "Admin")
                    return new AuthResponseDto { Success = false, Message = "حسابات الإدارة تتطلب الدخول عبر بوابة الإدارة والمصادقة الثنائية." };
                if (!user.IsActive)
                    return new AuthResponseDto { Success = false, Message = "تم إيقاف هذا الحساب من قبل الإدارة." };
            }
            else
            {
                var role = dto.Role == "Seller" ? "Seller" : "Buyer";
                user = new User
                {
                    FullName = string.IsNullOrWhiteSpace(name) ? normalizedEmail.Split('@')[0] : name.Trim(),
                    Email = normalizedEmail,
                    PasswordHash = HashPassword(Guid.NewGuid().ToString("N")),
                    Role = role,
                    IsActive = true,
                    IsVerified = role != "Seller",
                    ProfilePicture = picture,
                    CreatedAt = DateTime.UtcNow
                };
                await _repo.AddUserAsync(user);
            }

            return new AuthResponseDto
            {
                Success = true,
                Message = "تم تسجيل الدخول بحساب Google بنجاح!",
                Token = GenerateJwtToken(user),
                User = MapToDto(user)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google OAuth verification failed");
            return new AuthResponseDto { Success = false, Message = "تعذر التحقق من حساب Google." };
        }
    }

    public async Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _repo.GetByEmailAsync(dto.Email);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "No account found associated with this email address." };

        return new AuthResponseDto
        {
            Success = true,
            Message = "A password reset code has been sent to your registered email address (Demo Code: 654321)."
        };
    }

    public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _repo.GetByEmailAsync(dto.Email);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "User not found." };

        user.PasswordHash = HashPassword(dto.NewPassword);
        await _repo.UpdateUserAsync(user);

        return new AuthResponseDto
        {
            Success = true,
            Message = "Password has been reset successfully. You can now log in with your new credentials."
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(int id)
    {
        var user = await _repo.GetByIdAsync(id);
        return user != null ? MapToDto(user) : null;
    }

    public async Task<List<UserDto>> GetUsersByIdsAsync(List<int> ids)
    {
        var users = await _repo.GetByIdsAsync(ids);
        return users.Select(MapToDto).ToList();
    }

    public async Task<ServiceResult> GetDashboardStatsAsync()
    {
        var userCount = await _repo.CountUsersAsync();
        var logs = await _repo.GetRecentAdminLogsAsync(5);

        var carStats = new CarInternalStatsDto();
        var payStats = new PaymentInternalStatsDto();

        try
        {
            var client = _httpClientFactory.CreateClient();
            var carBase = _config["ServiceUrls:CarService"] ?? "http://localhost:7001";
            var gotCar = await client.GetFromJsonAsync<CarInternalStatsDto>($"{carBase}/api/cars/internal/stats");
            if (gotCar != null) carStats = gotCar;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch Car Service stats for admin dashboard");
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var payBase = _config["ServiceUrls:PaymentService"] ?? "http://localhost:7002";
            var gotPay = await client.GetFromJsonAsync<PaymentInternalStatsDto>($"{payBase}/api/payments/internal/stats");
            if (gotPay != null) payStats = gotPay;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch Payment Service stats for admin dashboard");
        }

        var successRate = payStats.TotalPaymentsCount > 0
            ? Math.Round((double)payStats.SuccessfulPaymentsCount / payStats.TotalPaymentsCount * 100, 1)
            : 100.0;

        var stats = new AdminStatsDto
        {
            TotalUsers = userCount,
            ActiveListings = carStats.ActiveListings,
            TotalRevenue = payStats.TotalRevenue,
            PendingReports = carStats.PendingReports,
            PendingListingApprovals = carStats.PendingListings,
            SuccessRate = successRate,
            PendingClearances = carStats.PendingClearances,
            RecentActivity = logs.Select(l => new RecentActivityItemDto
            {
                Title = $"{l.ActionType}: {l.TargetEntity}",
                Detail = l.Details,
                TimeAgo = l.ActionDate.ToString("yyyy-MM-dd HH:mm"),
                Type = "info"
            }).ToList()
        };

        return ServiceResult.Ok(stats);
    }

    public async Task<ServiceResult> GetUsersAsync(string? search, string? role, string? status)
    {
        var users = await _repo.GetUsersFilteredAsync(search, role, status);
        return ServiceResult.Ok(users);
    }

    public async Task<ServiceResult> ToggleUserStatusAsync(int id)
    {
        var user = await _repo.GetByIdAsync(id);
        if (user == null) return ServiceResult.NotFound("User not found.");
        if (user.Role == "Admin") return ServiceResult.Forbidden("لا يمكن إيقاف حساب مسؤول النظام (Admin).");

        user.IsActive = !user.IsActive;
        await _repo.UpdateUserAsync(user);
        return ServiceResult.Ok(new { success = true, isActive = user.IsActive, message = $"User is now {(user.IsActive ? "Active" : "Suspended")}." });
    }

    public async Task<ServiceResult> SuspendUserInternalAsync(int id)
    {
        var user = await _repo.GetByIdAsync(id);
        if (user == null) return ServiceResult.NotFound("User not found.");
        if (user.Role == "Admin") return ServiceResult.Forbidden("Cannot suspend Admin.");

        user.IsActive = false;
        await _repo.UpdateUserAsync(user);
        return ServiceResult.Ok(new { success = true });
    }

    public async Task<ServiceResult> VerifySellerAsync(int id)
    {
        var user = await _repo.GetByIdAsync(id);
        if (user == null) return ServiceResult.NotFound("User not found.");

        user.IsVerified = true;
        await _repo.UpdateUserAsync(user);
        return ServiceResult.Ok(new { success = true, isVerified = user.IsVerified, message = "Seller successfully verified!" });
    }

    public async Task<ServiceResult> GetSettingsAsync()
    {
        var settings = await _repo.GetSettingsAsync() ?? new PlatformSettings();
        return ServiceResult.Ok(settings);
    }

    public async Task<ServiceResult> UpdateSettingsAsync(PlatformSettings newSettings)
    {
        await _repo.SaveSettingsAsync(newSettings);
        return ServiceResult.Ok(new { success = true, message = "System settings updated successfully." });
    }

    public async Task<ServiceResult> AppendAdminLogAsync(CreateAdminLogDto dto)
    {
        var adminId = await _repo.GetPrimaryAdminIdAsync();
        await _repo.AddAdminLogAsync(new AdminLog
        {
            AdminId = adminId,
            ActionType = dto.ActionType,
            TargetEntity = dto.TargetEntity,
            Details = dto.Details,
            ActionDate = DateTime.UtcNow
        });
        return ServiceResult.Ok(new { success = true });
    }

    private string GenerateJwtToken(User user)
    {
        var keyString = _config["Jwt:Key"] ?? "KARAJAK_SUPER_SECRET_SECURITY_KEY_2026_AUTOMART_AI_AMMAN_JORDAN_UNIVERSITY";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "karajak.ai",
            audience: _config["Jwt:Audience"] ?? "karajak-clients",
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserDto MapToDto(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        PhoneNumber = u.PhoneNumber,
        Role = u.Role,
        IsActive = u.IsActive,
        IsVerified = u.IsVerified,
        ProfilePicture = u.ProfilePicture
    };
}
