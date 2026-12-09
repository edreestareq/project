using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Car_Service.Domain.Common;

namespace Car_Service.Domain.Entities;

public class Review
{
    [Key]
    public int Id { get; set; }

    public int BuyerId { get; set; }

    [NotMapped]
    public UserSummary? Buyer { get; set; }

    public int SellerId { get; set; }

    public int? CarId { get; set; }
    [JsonIgnore]
    public Car? Car { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
