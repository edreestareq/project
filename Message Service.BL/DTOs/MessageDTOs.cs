using System.ComponentModel.DataAnnotations;

namespace Message_Service.BL.DTOs;

public class SendMessageDto
{
    [Required]
    public int ReceiverId { get; set; }
    public int? CarId { get; set; }
    [Required]
    public string Content { get; set; } = string.Empty;
}
