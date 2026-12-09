using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Message_Service.Domain.Common;

namespace Message_Service.Domain.Entities;

public class ChatMessage
{
    [Key]
    public int Id { get; set; }

    public int SenderId { get; set; }
    [NotMapped]
    public UserRef? Sender { get; set; }

    public int ReceiverId { get; set; }
    [NotMapped]
    public UserRef? Receiver { get; set; }

    public int? CarId { get; set; }
    [NotMapped]
    public CarRef? Car { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
}
