using Payment_Service.BL.Common;
using Payment_Service.BL.DTOs;

namespace Payment_Service.BL.Interfaces;

public interface IPaymentService
{
    Task<ServiceResult> CheckoutAsync(CheckoutDto dto);
    Task<ServiceResult> GetTransactionsAsync(string? status);
    Task<byte[]> ExportTransactionsCsvAsync();
    Task<ServiceResult> GetByBookingsInternalAsync(List<int> bookingIds);
    Task<ServiceResult> GetInternalStatsAsync();
}
