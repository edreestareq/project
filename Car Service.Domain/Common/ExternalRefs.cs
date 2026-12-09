namespace Car_Service.Domain.Common;

public class UserSummary
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; }
    public string? ProfilePicture { get; set; }
}

public class PaymentSummary
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string TransactionCode { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public string? ReceiptUrl { get; set; }
}
