using System.ComponentModel.DataAnnotations;

namespace Payment_Service.BL.DTOs;

public class CheckoutDto
{
    [Required]
    public int BookingId { get; set; }
    public string PaymentMethod { get; set; } = "Credit Card";
    public string? CardholderName { get; set; }
    public string? CardNumber { get; set; }
    public string? ExpiryDate { get; set; }
    public string? Cvv { get; set; }
}
