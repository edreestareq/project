using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Car_Service.Domain.Common;

namespace Car_Service.Domain.Entities;

public class Car
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int SellerId { get; set; }

    [NotMapped]
    public UserSummary? Seller { get; set; }

    [Required, MaxLength(50)]
    public string Brand { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    public int Year { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public int Mileage { get; set; }

    [MaxLength(30)]
    public string FuelType { get; set; } = "Petrol";

    [MaxLength(30)]
    public string Transmission { get; set; } = "Automatic";

    [MaxLength(30)]
    public string Color { get; set; } = "Black";

    [MaxLength(100)]
    public string Location { get; set; } = "Amman, Jordan";

    public string Description { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Status { get; set; } = "Available";

    [MaxLength(30)]
    public string? DriveTrain { get; set; } = "AWD";

    public string? BatteryCapacity { get; set; }
    public string? ChargingType { get; set; }
    public int? RangePerCharge { get; set; }
    public string? EngineSize { get; set; }
    public string? FuelConsumption { get; set; }
    public string? HybridMode { get; set; }
    public string? KeyFeatures { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CarImage> Images { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}
