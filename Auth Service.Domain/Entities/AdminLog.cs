using System.ComponentModel.DataAnnotations;

namespace Auth_Service.Domain.Entities;

public class AdminLog
{
    [Key]
    public int Id { get; set; }
    public int AdminId { get; set; }
    [MaxLength(100)]
    public string ActionType { get; set; } = string.Empty;
    [MaxLength(150)]
    public string TargetEntity { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime ActionDate { get; set; } = DateTime.UtcNow;
}
