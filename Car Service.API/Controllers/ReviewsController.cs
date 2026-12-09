using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Car_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;
    public ReviewsController(IReviewService reviewService) => _reviewService = reviewService;

    [HttpPost]
    public async Task<IActionResult> SubmitReview([FromBody] SubmitReviewDto dto, [FromQuery] int buyerId)
    {
        var res = await _reviewService.SubmitReviewAsync(dto, buyerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("seller/{sellerId:int}")]
    public async Task<IActionResult> GetSellerReviews(int sellerId)
    {
        var res = await _reviewService.GetSellerReviewsAsync(sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }
}
