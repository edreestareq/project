using System.Net.Http.Json;
using Analysis_Service.BL.Common;
using Analysis_Service.BL.Interfaces;
using Analysis_Service.Domain.Common;
using Analysis_Service.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Analysis_Service.BL.Services;

public class AiQueryService : IAiQueryService
{
    private readonly IAnalysisRepository _repo;
    private readonly IAiService _aiService;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<AiQueryService> _logger;

    public AiQueryService(
        IAnalysisRepository repo,
        IAiService aiService,
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<AiQueryService> logger)
    {
        _repo = repo;
        _aiService = aiService;
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    private string CarBase => _config["ServiceUrls:CarService"] ?? "http://localhost:7001";

    private async Task<List<CarSnapshot>> FetchCarsAsync(string path)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            return await client.GetFromJsonAsync<List<CarSnapshot>>($"{CarBase}{path}") ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Analysis Service failed to fetch cars from {Path}", path);
            return new List<CarSnapshot>();
        }
    }

    public async Task<ServiceResult> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return ServiceResult.BadRequest("Search query is required.");

        await _repo.LogQueryAsync(new AiQueryLog { QueryType = "Search", PromptText = query });
        var cars = await FetchCarsAsync("/api/cars/internal/available?includeReserved=true");
        var result = await _aiService.SearchWithAiAsync(query, cars);
        return ServiceResult.Ok(result);
    }

    public async Task<ServiceResult> GetRecommendationsAsync(int? userId)
    {
        var cars = await FetchCarsAsync("/api/cars/internal/available?includeReserved=false");
        var result = await _aiService.GetRecommendationsAsync(userId, cars);
        return ServiceResult.Ok(result);
    }

    public async Task<ServiceResult> GetCarInsightsAsync(int carId)
    {
        try
        {
            var client = _httpFactory.CreateClient();
            var resp = await client.GetAsync($"{CarBase}/api/cars/{carId}");
            if (!resp.IsSuccessStatusCode) return ServiceResult.NotFound("Vehicle not found.");
            var car = await resp.Content.ReadFromJsonAsync<CarSnapshot>();
            if (car == null) return ServiceResult.NotFound("Vehicle not found.");

            await _repo.LogQueryAsync(new AiQueryLog { QueryType = "CarInsights", CarId = carId, PromptText = $"{car.Year} {car.Brand} {car.Model}" });
            var insights = await _aiService.GetCarInsightsAsync(car);
            return ServiceResult.Ok(insights);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get car insights for {CarId}", carId);
            return ServiceResult.NotFound("Vehicle not found.");
        }
    }

    public async Task<ServiceResult> AskAssistantAsync(string message, string? context)
    {
        if (string.IsNullOrWhiteSpace(message))
            return ServiceResult.BadRequest("Message is required.");

        await _repo.LogQueryAsync(new AiQueryLog { QueryType = "Assistant", PromptText = message });
        var reply = await _aiService.AskAssistantAsync(message, context);
        return ServiceResult.Ok(new { reply });
    }

    public async Task<ServiceResult> GetSellerInsightsAsync(int sellerId)
    {
        var listings = await FetchCarsAsync($"/api/cars/internal/available?sellerId={sellerId}");
        var insights = await _aiService.GenerateSellerInsightsAsync(listings);
        return ServiceResult.Ok(new { insights });
    }
}
