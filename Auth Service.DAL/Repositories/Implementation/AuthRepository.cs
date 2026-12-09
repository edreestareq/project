using Auth_Service.BL.Interfaces;
using Auth_Service.DAL.Context;
using Auth_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth_Service.DAL.Repositories.Implementation;

public class AuthRepository : IAuthRepository
{
    private readonly AuthDbContext _context;
    public AuthRepository(AuthDbContext context) => _context = context;

    public Task<bool> EmailExistsAsync(string email)
    {
        var norm = email.Trim().ToLower();
        return _context.Users.AnyAsync(u => u.Email.ToLower() == norm);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        var norm = email.Trim().ToLower();
        return _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == norm);
    }

    public Task<User?> GetAdminByIdOrEmailAsync(string adminIdOrEmail)
    {
        var norm = adminIdOrEmail.Trim().ToLower();
        return _context.Users.FirstOrDefaultAsync(u =>
            (u.Email.ToLower() == norm || u.FullName.ToLower() == norm) && u.Role == "Admin");
    }

    public Task<User?> GetByIdAsync(int id) => _context.Users.FirstOrDefaultAsync(u => u.Id == id);

    public async Task<List<User>> GetByIdsAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return new List<User>();
        var distinct = ids.Distinct().ToList();
        return await _context.Users.Where(u => distinct.Contains(u.Id)).ToListAsync();
    }

    public async Task<List<User>> GetUsersFilteredAsync(string? search, string? role, string? status)
    {
        var query = _context.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(s) || u.Email.ToLower().Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(role) && role != "All")
        {
            var r = role.Trim().ToLower();
            query = query.Where(u => u.Role.ToLower() == r);
        }
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            bool active = status.Trim().Equals("active", StringComparison.OrdinalIgnoreCase);
            query = query.Where(u => u.IsActive == active);
        }
        return await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
    }

    public Task<int> CountUsersAsync() => _context.Users.CountAsync();

    public Task<int> GetPrimaryAdminIdAsync() =>
        _context.Users.Where(u => u.Role == "Admin").OrderBy(u => u.Id).Select(u => u.Id).FirstOrDefaultAsync();

    public async Task<User> AddUserAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task UpdateUserAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public Task<PlatformSettings?> GetSettingsAsync() => _context.PlatformSettings.FirstOrDefaultAsync();

    public async Task SaveSettingsAsync(PlatformSettings newSettings)
    {
        var existing = await _context.PlatformSettings.FirstOrDefaultAsync();
        if (existing == null)
        {
            _context.PlatformSettings.Add(new PlatformSettings
            {
                PlatformName = newSettings.PlatformName,
                SupportEmail = newSettings.SupportEmail,
                BaseCurrency = newSettings.BaseCurrency,
                MaintenanceMode = newSettings.MaintenanceMode,
                AiValuationEngine = newSettings.AiValuationEngine,
                GlobalDarkMode = newSettings.GlobalDarkMode,
                GeminiModel = newSettings.GeminiModel
            });
        }
        else
        {
            existing.PlatformName = newSettings.PlatformName;
            existing.SupportEmail = newSettings.SupportEmail;
            existing.BaseCurrency = newSettings.BaseCurrency;
            existing.MaintenanceMode = newSettings.MaintenanceMode;
            existing.AiValuationEngine = newSettings.AiValuationEngine;
            existing.GlobalDarkMode = newSettings.GlobalDarkMode;
        }
        await _context.SaveChangesAsync();
    }

    public async Task AddAdminLogAsync(AdminLog log)
    {
        _context.AdminLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public Task<List<AdminLog>> GetRecentAdminLogsAsync(int count) =>
        _context.AdminLogs.OrderByDescending(l => l.ActionDate).Take(count).ToListAsync();
}
