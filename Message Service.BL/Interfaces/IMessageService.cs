using Message_Service.BL.Common;
using Message_Service.BL.DTOs;

namespace Message_Service.BL.Interfaces;

public interface IMessageService
{
    Task<ServiceResult> GetConversationsAsync(int userId);
    Task<ServiceResult> GetThreadAsync(int userId, int otherUserId, int? carId);
    Task<ServiceResult> SendMessageAsync(SendMessageDto dto, int senderId);
}
