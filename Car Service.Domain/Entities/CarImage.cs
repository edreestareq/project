using System.ComponentModel.DataAnnotations;

namespace Car_Service.Domain.Entities;

public class CarImage
{
    [Key]
    public int Id { get; set; }
    public int CarId { get; set; }
    [Required, MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; } = false;
}
