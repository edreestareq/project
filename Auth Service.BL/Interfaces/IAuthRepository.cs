using Auth_Service.Domain.Entities;

namespace Auth_Service.BL.Interfaces;

public interface IAuthRepository
{
    Task<bool> EmailExistsAsync(string email);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetAdminByIdOrEmailAsync(string adminIdOrEmail);
    Task<User?> GetByIdAsync(int id);
    Task<List<User>> GetByIdsAsync(List<int> ids);
    Task<List<User>> GetUsersFilteredAsync(string? search, string? role, string? status);
    Task<int> CountUsersAsync();
    Task<int> GetPrimaryAdminIdAsync();
    Task<User> AddUserAsync(User user);
    Task UpdateUserAsync(User user);
    Task<PlatformSettings?> GetSettingsAsync();
    Task SaveSettingsAsync(PlatformSettings settings);
    Task AddAdminLogAsync(AdminLog log);
    Task<List<AdminLog>> GetRecentAdminLogsAsync(int count);
}
