using System.ComponentModel.DataAnnotations;

namespace Notification_Service.Domain.Entities;

public class Notification
{
    [Key]
    public int Id { get; set; }
    public int UserId { get; set; }
    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Content { get; set; } = string.Empty;
    [MaxLength(50)]
    public string Type { get; set; } = "General";
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
