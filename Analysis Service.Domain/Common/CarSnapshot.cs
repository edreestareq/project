namespace Analysis_Service.Domain.Common;

public class SellerSnapshot
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public string? ProfilePicture { get; set; }
}

public class CarImageSnapshot
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}

public class CarSnapshot
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public SellerSnapshot? Seller { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal Price { get; set; }
    public int Mileage { get; set; }
    public string FuelType { get; set; } = "Petrol";
    public string Transmission { get; set; } = "Automatic";
    public string Color { get; set; } = "Black";
    public string Location { get; set; } = "Amman, Jordan";
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Available";
    public string? DriveTrain { get; set; }
    public int? RangePerCharge { get; set; }
    public List<CarImageSnapshot> Images { get; set; } = new();
}
