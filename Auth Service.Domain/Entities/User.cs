using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Auth_Service.Domain.Entities;

public class User
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(100), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Role { get; set; } = "Buyer"; // Buyer, Seller, Admin

    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;

    [MaxLength(255)]
    public string? ProfilePicture { get; set; }
    public string? VerificationDocument { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
