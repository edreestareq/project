using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Payment_Service.Domain.Common;

namespace Payment_Service.Domain.Entities;

public class Payment
{
    [Key]
    public int Id { get; set; }

    public int BookingId { get; set; }
    public int BuyerId { get; set; }

    [NotMapped]
    public BookingRef? Booking { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [MaxLength(50)]
    public string PaymentMethod { get; set; } = "Credit Card";

    [MaxLength(30)]
    public string PaymentStatus { get; set; } = "Successful";

    [MaxLength(50)]
    public string TransactionCode { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    public string? ReceiptUrl { get; set; }
}
