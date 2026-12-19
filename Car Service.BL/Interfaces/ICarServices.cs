using Car_Service.BL.Common;
using Car_Service.BL.DTOs;

namespace Car_Service.BL.Interfaces;

public interface ICarService
{
    Task<ServiceResult> GetCarsAsync(CarFilterDto filter);
    Task<ServiceResult> GetCarByIdAsync(int id);
    Task<ServiceResult> GetMyListingsAsync(int sellerId);
    Task<ServiceResult> SaveUploadedImageAsync(Stream fileStream, string fileName, long length, string webRootPath);
    Task<ServiceResult> CreateListingAsync(CarUpsertDto dto, int sellerId);
    Task<ServiceResult> UpdateListingAsync(int id, CarUpsertDto dto, int sellerId);
    Task<ServiceResult> DeleteListingAsync(int id, int sellerId);
    Task<ServiceResult> GetAdminListingsAsync(string? status);
    Task<ServiceResult> ModerateListingAsync(int id, ListingModerationDto dto);
    Task<ServiceResult> GetInternalAvailableCarsAsync(bool includeReserved, int? sellerId);
    Task<ServiceResult> GetInternalCarsBatchAsync(List<int> ids);
    Task<ServiceResult> GetInternalStatsAsync();
}

public interface IBookingService
{
    Task<ServiceResult> CreateBookingAsync(BookingCreateDto dto, int buyerId);
    Task<ServiceResult> GetMyBookingsAsync(int buyerId);
    Task<ServiceResult> GetSellerBookingsAsync(int sellerId);
    Task<ServiceResult> UpdateBookingStatusAsync(int id, BookingStatusUpdateDto dto);
    Task<ServiceResult> GetInvoiceAsync(int id, int? requesterId = null, string? requesterRole = null);
    Task<ServiceResult> GetInternalBookingAsync(int id);
    Task<ServiceResult> GetInternalBookingsBatchAsync(List<int> ids);
    Task<ServiceResult> CompleteBookingPaymentInternalAsync(int id);
}

public interface IReviewService
{
    Task<ServiceResult> SubmitReviewAsync(SubmitReviewDto dto, int buyerId);
    Task<ServiceResult> GetSellerReviewsAsync(int sellerId);
}

public interface IReportService
{
    Task<ServiceResult> CreateReportAsync(CreateReportDto dto, int reporterId);
    Task<ServiceResult> GetAdminReportsAsync();
    Task<ServiceResult> ActionReportAsync(int id, ReportActionDto dto);
}
