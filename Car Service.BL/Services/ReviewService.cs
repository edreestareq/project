using Car_Service.BL.Common;
using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Services;

public class ReviewService : IReviewService
{
    private readonly ICarRepository _repo;
    private readonly IServiceIntegrationClient _integration;

    public ReviewService(ICarRepository repo, IServiceIntegrationClient integration)
    {
        _repo = repo;
        _integration = integration;
    }

    public async Task<ServiceResult> SubmitReviewAsync(SubmitReviewDto dto, int buyerId)
    {
        var buyer = await _integration.GetUserAsync(buyerId);
        var seller = await _integration.GetUserAsync(dto.SellerId);
        if (buyer == null || seller == null)
            return ServiceResult.BadRequest("Invalid buyer or seller ID.");

        var review = new Review
        {
            BuyerId = buyerId,
            SellerId = dto.SellerId,
            CarId = dto.CarId,
            Rating = Math.Clamp(dto.Rating, 1, 5),
            Comment = dto.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _repo.AddReviewAsync(review);

        await _integration.SendNotificationAsync(
            dto.SellerId,
            "New Review Received",
            $"{buyer.FullName} left a {dto.Rating}-star review: \"{dto.Comment}\"",
            "General");

        return ServiceResult.Ok(new { success = true, reviewId = review.Id, message = "Review submitted successfully!" });
    }

    public async Task<ServiceResult> GetSellerReviewsAsync(int sellerId)
    {
        var reviews = await _repo.GetSellerReviewsAsync(sellerId);
        var users = await _integration.GetUsersMapAsync(reviews.Select(r => r.BuyerId));
        foreach (var r in reviews)
        {
            if (users.TryGetValue(r.BuyerId, out var buyer)) r.Buyer = buyer;
        }

        var avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 0.0;
        return ServiceResult.Ok(new
        {
            AverageRating = avgRating,
            TotalReviews = reviews.Count,
            Reviews = reviews
        });
    }
}
