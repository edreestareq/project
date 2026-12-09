using System.ComponentModel.DataAnnotations;

namespace Car_Service.BL.DTOs;

public class CarFilterDto
{
    public string? SearchQuery { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? MinYear { get; set; }
    public int? MaxYear { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? MaxMileage { get; set; }
    public string? FuelType { get; set; }
    public string? Transmission { get; set; }
    public string? Location { get; set; }
    public string? SortBy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class CarUpsertDto
{
    [Required]
    public string Brand { get; set; } = string.Empty;
    [Required]
    public string Model { get; set; } = string.Empty;
    [Required]
    public int Year { get; set; }
    [Required]
    public decimal Price { get; set; }
    public int Mileage { get; set; }
    public string FuelType { get; set; } = "Petrol";
    public string Transmission { get; set; } = "Automatic";
    public string Color { get; set; } = "Black";
    public string Location { get; set; } = "Amman, Jordan";
    public string Description { get; set; } = string.Empty;
    public string? DriveTrain { get; set; } = "AWD";
    public string? BatteryCapacity { get; set; }
    public string? ChargingType { get; set; }
    public int? RangePerCharge { get; set; }
    public string? EngineSize { get; set; }
    public string? FuelConsumption { get; set; }
    public string? HybridMode { get; set; }
    public List<string> Images { get; set; } = new();
    public List<string> KeyFeatures { get; set; } = new();
}

public class BookingCreateDto
{
    [Required]
    public int CarId { get; set; }
    public DateTime ScheduledHandoverDate { get; set; }
    public string ScheduledTimeSlot { get; set; } = "09:00 AM";
    public string DeliveryLocation { get; set; } = "KARAJAK Delivery Center";
    public decimal OfferAmount { get; set; }
    public string? Notes { get; set; }
    public string PaymentMethod { get; set; } = "Credit Card";
}

public class BookingStatusUpdateDto
{
    public string Status { get; set; } = "Approved";
    public string? Reason { get; set; }
}

public class SubmitReviewDto
{
    [Required]
    public int SellerId { get; set; }
    public int? CarId { get; set; }
    [Range(1, 5)]
    public int Rating { get; set; }
    [Required]
    public string Comment { get; set; } = string.Empty;
}

public class CreateReportDto
{
    [Required]
    public string TargetType { get; set; } = "Listing";
    [Required]
    public int TargetId { get; set; }
    [Required]
    public string Reason { get; set; } = string.Empty;
    public string Priority { get; set; } = "Standard";
}

public class ListingModerationDto
{
    public string Action { get; set; } = "Approve";
    public string? Reason { get; set; }
    public bool Reviewed { get; set; }
}

public class ReportActionDto
{
    public string Action { get; set; } = "Dismiss";
    public string? Note { get; set; }
}
