namespace Message_Service.Domain.Common;

public class UserRef
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public string? ProfilePicture { get; set; }
}

public class CarImageRef
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}

public class CarRef
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal Price { get; set; }
    public int Mileage { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<CarImageRef> Images { get; set; } = new();
}
