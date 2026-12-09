using Analysis_Service.BL.Common;
using Analysis_Service.BL.DTOs;
using Analysis_Service.Domain.Common;
using Analysis_Service.Domain.Entities;

namespace Analysis_Service.BL.Interfaces;

public interface IAnalysisRepository
{
    Task LogQueryAsync(AiQueryLog log);
}

public interface IAiService
{
    Task<AiSearchResponseDto> SearchWithAiAsync(string naturalLanguageQuery, List<CarSnapshot> availableCars);
    Task<List<CarWithAiScoreDto>> GetRecommendationsAsync(int? userId, List<CarSnapshot> availableCars);
    Task<CarWithAiScoreDto> GetCarInsightsAsync(CarSnapshot car);
    Task<string> AskAssistantAsync(string message, string? currentContext);
    Task<string> GenerateSellerInsightsAsync(List<CarSnapshot> sellerListings);
}

public interface IAiQueryService
{
    Task<ServiceResult> SearchAsync(string query);
    Task<ServiceResult> GetRecommendationsAsync(int? userId);
    Task<ServiceResult> GetCarInsightsAsync(int carId);
    Task<ServiceResult> AskAssistantAsync(string message, string? context);
    Task<ServiceResult> GetSellerInsightsAsync(int sellerId);
}
