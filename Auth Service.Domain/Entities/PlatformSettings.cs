using System.ComponentModel.DataAnnotations;

namespace Auth_Service.Domain.Entities;

public class PlatformSettings
{
    [Key]
    public int Id { get; set; }
    [MaxLength(100)]
    public string PlatformName { get; set; } = "KARAJAK AI";
    [MaxLength(150)]
    public string SupportEmail { get; set; } = "support@karajak.ai";
    [MaxLength(30)]
    public string BaseCurrency { get; set; } = "USD ($)";
    public bool MaintenanceMode { get; set; } = false;
    public bool AiValuationEngine { get; set; } = true;
    public bool GlobalDarkMode { get; set; } = true;
    [MaxLength(60)]
    public string GeminiModel { get; set; } = "gemini-1.5-flash";
}
