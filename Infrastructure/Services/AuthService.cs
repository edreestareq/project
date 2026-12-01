using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using AspnetStarterApp.Infrastructure.Data;
using AspnetStarterApp.Application.Interfaces;
using AspnetStarterApp.Application.DTOs;
using AspnetStarterApp.Domain.Entities;

namespace AspnetStarterApp.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly KarajakDbContext _context;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AuthService> _logger;
        private static readonly Dictionary<string, (int UserId, string Code, DateTime Expiry)> Admin2FaStore = new();

        public AuthService(
            KarajakDbContext context,
            IConfiguration config,
            IEmailService emailService,
            IHttpClientFactory httpClientFactory,
            ILogger<AuthService> logger)
        {
            _context = context;
            _config = config;
            _emailService = emailService;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var exists = await _context.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower());
            if (exists)
            {
                return new AuthResponseDto { Success = false, Message = "Email is already registered. Please login or use a different email." };
            }

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.Trim().ToLower(),
                PasswordHash = DbInitializer.HashPassword(dto.Password),
                PhoneNumber = dto.PhoneNumber?.Trim() ?? string.Empty,
                Role = (dto.Role == "Seller") ? "Seller" : "Buyer",
                IsActive = true,
                IsVerified = dto.Role != "Seller", // Sellers require verification
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(user);
            return new AuthResponseDto
            {
                Success = true,
                Message = "Registration successful!",
                Token = token,
                User = MapToDto(user)
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var hashedPassword = DbInitializer.HashPassword(dto.Password);
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.ToLower().Trim());

            if (user == null || user.PasswordHash != hashedPassword)
            {
                return new AuthResponseDto { Success = false, Message = "Invalid email or password." };
            }

            if (!user.IsActive)
            {
                return new AuthResponseDto { Success = false, Message = "This account has been suspended by an administrator." };
            }

            var token = GenerateJwtToken(user);
            return new AuthResponseDto
            {
                Success = true,
                Message = "Login successful!",
                Token = token,
                User = MapToDto(user)
            };
        }

        public async Task<AuthResponseDto> AdminLoginAsync(AdminLoginDto dto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => (u.Email.ToLower() == dto.AdminIdOrEmail.ToLower().Trim() ||
                                          u.FullName.ToLower() == dto.AdminIdOrEmail.ToLower().Trim()) &&
                                          u.Role == "Admin");

            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "Admin account not found or insufficient privileges." };
            }

            var hashed = DbInitializer.HashPassword(dto.Password);
            if (user.PasswordHash != hashed)
            {
                return new AuthResponseDto { Success = false, Message = "Invalid admin password." };
            }

            // Generate cryptographically random 6-digit OTP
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
            {
                return new AuthResponseDto { Success = false, Message = "انتهت صلاحية جلسة التحقق. يرجى تسجيل الدخول من جديد." };
            }

            if (code.Trim() != entry.Code)
            {
                return new AuthResponseDto { Success = false, Message = "رمز التحقق (OTP) غير صحيح." };
            }

            var user = await _context.Users.FindAsync(entry.UserId);
            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            Admin2FaStore.Remove(tempToken);
            var token = GenerateJwtToken(user);
            return new AuthResponseDto
            {
                Success = true,
                Message = "تم التحقق الثنائي وتسجيل الدخول بنجاح!",
                Token = token,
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
                {
                    return new AuthResponseDto { Success = false, Message = "رمز المصادقة من Google غير صالح أو منتهي الصلاحية." };
                }

                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                var aud = root.TryGetProperty("aud", out var a) ? a.GetString() : null;
                var email = root.TryGetProperty("email", out var em) ? em.GetString() : null;
                var verified = root.TryGetProperty("email_verified", out var ev) ? ev.GetString() : null;
                var name = root.TryGetProperty("name", out var nm) ? nm.GetString() : null;
                var picture = root.TryGetProperty("picture", out var pic) ? pic.GetString() : null;

                if (aud != clientId || verified != "true" || string.IsNullOrWhiteSpace(email))
                {
                    return new AuthResponseDto { Success = false, Message = "فشل التحقق من حساب Google." };
                }

                var normalizedEmail = email.Trim().ToLower();
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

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
                        PasswordHash = DbInitializer.HashPassword(Guid.NewGuid().ToString("N")),
                        Role = role,
                        IsActive = true,
                        IsVerified = role != "Seller",
                        ProfilePicture = picture,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();
                }

                var token = GenerateJwtToken(user);
                return new AuthResponseDto
                {
                    Success = true,
                    Message = "تم تسجيل الدخول بحساب Google بنجاح!",
                    Token = token,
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
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.ToLower().Trim());
            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "No account found associated with this email address." };
            }

            // In production, an email with a secure reset link would be dispatched.
            return new AuthResponseDto
            {
                Success = true,
                Message = "A password reset code has been sent to your registered email address (Demo Code: 654321)."
            };
        }

        public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.ToLower().Trim());
            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            user.PasswordHash = DbInitializer.HashPassword(dto.NewPassword);
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                Success = true,
                Message = "Password has been reset successfully. You can now log in with your new credentials."
            };
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            return user != null ? MapToDto(user) : null;
        }

        public string GenerateJwtToken(User user)
        {
            var keyString = _config["Jwt:Key"] ?? "KARAJAK_SUPER_SECRET_SECURITY_KEY_2026_AUTOMART_AI_AMMAN";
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
            IsVerified = u.IsVerified,
            ProfilePicture = u.ProfilePicture
        };
    }
}
