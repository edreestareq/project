using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Car_Service.Domain.Common;

namespace Car_Service.Domain.Entities;

public class Report
{
    [Key]
    public int Id { get; set; }

    public int ReporterId { get; set; }

    [NotMapped]
    public UserSummary? Reporter { get; set; }

    [MaxLength(30)]
    public string TargetType { get; set; } = "Listing";

    public int TargetId { get; set; }

    [MaxLength(150)]
    public string TargetTitle { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Priority { get; set; } = "Standard";

    [MaxLength(30)]
    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
