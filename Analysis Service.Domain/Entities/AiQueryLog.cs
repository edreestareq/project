using System.ComponentModel.DataAnnotations;

namespace Analysis_Service.Domain.Entities;

public class AiQueryLog
{
    [Key]
    public int Id { get; set; }
    [MaxLength(50)]
    public string QueryType { get; set; } = "Search";
    public string PromptText { get; set; } = string.Empty;
    public int? UserId { get; set; }
    public int? CarId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
