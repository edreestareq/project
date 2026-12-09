using Auth_Service.BL.Services;
using Auth_Service.Domain.Entities;

namespace Auth_Service.DAL.Context;

public static class AuthDbInitializer
{
    public static void Initialize(AuthDbContext context)
    {
        context.Database.EnsureCreated();
        if (context.Users.Any()) return;

        // Deterministic insert order so Admin=1, Seller=2, Buyer=3 in SQL Server IDENTITY(1,1)
        context.Users.Add(new User
        {
            FullName = "مسؤول النظام الرئيسي (System Administrator)",
            Email = "admin@karajak.ai",
            PasswordHash = AuthService.HashPassword("Admin123!"),
            PhoneNumber = "+962 79 000 0001",
            Role = "Admin",
            IsActive = true,
            IsVerified = true,
            ProfilePicture = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?auto=format&fit=crop&w=200&q=80",
            CreatedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        context.Users.Add(new User
        {
            FullName = "معرض الكراج الذكي",
            Email = "seller@karajak.ai",
            PasswordHash = AuthService.HashPassword("Seller123!"),
            PhoneNumber = "+962 79 123 4567",
            Role = "Seller",
            IsActive = true,
            IsVerified = true,
            ProfilePicture = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=200&q=80",
            VerificationDocument = "DEALER_LICENSE_OFFICIAL.pdf",
            CreatedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        context.Users.Add(new User
        {
            FullName = "علي حسن (مشتري)",
            Email = "buyer@karajak.ai",
            PasswordHash = AuthService.HashPassword("Buyer123!"),
            PhoneNumber = "+962 79 987 6543",
            Role = "Buyer",
            IsActive = true,
            IsVerified = true,
            ProfilePicture = "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=200&q=80",
            CreatedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        context.PlatformSettings.Add(new PlatformSettings
        {
            PlatformName = "KARAJAK AI",
            SupportEmail = "support@karajak.ai",
            BaseCurrency = "USD ($)",
            MaintenanceMode = false,
            AiValuationEngine = true,
            GlobalDarkMode = true,
            GeminiModel = "gemini-1.5-flash"
        });
        context.SaveChanges();
    }
}
