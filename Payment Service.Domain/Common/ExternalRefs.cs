namespace Payment_Service.Domain.Common;

public class UserRef
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class CarRef
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class BookingRef
{
    public int Id { get; set; }
    public int BuyerId { get; set; }
    public int CarId { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PurchaseMode { get; set; } = "Standard";
    public decimal OfferAmount { get; set; }
    public CarRef? Car { get; set; }
    public UserRef? Buyer { get; set; }
}
