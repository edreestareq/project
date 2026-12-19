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

    [Range(1, 100_000, ErrorMessage = "Page must be between 1 and 100000.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 12;
}

public class CarUpsertDto : IValidatableObject
{
    public const int MinModelYear = 1900;
    public const decimal MaxVehiclePrice = 100_000_000m;
    public const int MaxVehicleMileage = 5_000_000;

    [Required(AllowEmptyStrings = false)]
    public string Brand { get; set; } = string.Empty;
    [Required(AllowEmptyStrings = false)]
    public string Model { get; set; } = string.Empty;
    [Required]
    public int Year { get; set; }
    [Required]
    public decimal Price { get; set; }
    public int Mileage { get; set; }
    // Optional fields: omitted / null / blank inputs are accepted and normalized by CarService.
    public string? FuelType { get; set; } = "Petrol";
    public string? Transmission { get; set; } = "Automatic";
    public string? Color { get; set; } = "Black";
    public string? Location { get; set; } = "Amman, Jordan";
    public string? Description { get; set; } = string.Empty;
    public string? DriveTrain { get; set; } = "AWD";
    public string? BatteryCapacity { get; set; }
    public string? ChargingType { get; set; }
    public int? RangePerCharge { get; set; }
    public string? EngineSize { get; set; }
    public string? FuelConsumption { get; set; }
    public string? HybridMode { get; set; }
    public List<string>? Images { get; set; } = new();
    public List<string>? KeyFeatures { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var maxYear = DateTime.UtcNow.Year + 1;
        if (Year < MinModelYear || Year > maxYear)
        {
            yield return new ValidationResult(
                $"Year must be between {MinModelYear} and {maxYear}.",
                new[] { nameof(Year) });
        }

        if (Price <= 0 || Price > MaxVehiclePrice)
        {
            yield return new ValidationResult(
                $"Price must be greater than 0 and at most {MaxVehiclePrice:N0}.",
                new[] { nameof(Price) });
        }

        if (Mileage < 0 || Mileage > MaxVehicleMileage)
        {
            yield return new ValidationResult(
                $"Mileage must be between 0 and {MaxVehicleMileage:N0}.",
                new[] { nameof(Mileage) });
        }

        if (RangePerCharge.HasValue && RangePerCharge.Value < 0)
        {
            yield return new ValidationResult(
                "RangePerCharge cannot be negative.",
                new[] { nameof(RangePerCharge) });
        }
    }
}

public class BookingCreateDto
{
    [Required]
    public int CarId { get; set; }
    public DateTime? ScheduledHandoverDate { get; set; }
    public string ScheduledTimeSlot { get; set; } = "09:00 AM";
    public string DeliveryLocation { get; set; } = "KARAJAK Delivery Center";
    public decimal OfferAmount { get; set; }
    public string? Notes { get; set; }
    public string PaymentMethod { get; set; } = "Credit Card";
    public bool IsInstantPurchase { get; set; } = false;
}

public class BookingStatusUpdateDto
{
    public string? Status { get; set; }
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
