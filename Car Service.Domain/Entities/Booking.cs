using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Car_Service.Domain.Common;

namespace Car_Service.Domain.Entities;

public class Booking
{
    [Key]
    public int Id { get; set; }

    public int BuyerId { get; set; }

    [NotMapped]
    public UserSummary? Buyer { get; set; }

    public int CarId { get; set; }
    public Car? Car { get; set; }

    public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    public DateTime? ScheduledHandoverDate { get; set; }

    [MaxLength(50)]
    public string? ScheduledTimeSlot { get; set; }

    [MaxLength(30)]
    public string BookingStatus { get; set; } = "Pending";

    [MaxLength(20)]
    public string PurchaseMode { get; set; } = "Standard";

    [Column(TypeName = "decimal(18,2)")]
    public decimal OfferAmount { get; set; }

    [MaxLength(200)]
    public string? DeliveryLocation { get; set; } = "KARAJAK Delivery Center - Amman";

    public string? Notes { get; set; }

    [NotMapped]
    public PaymentSummary? Payment { get; set; }
}
