using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Car_Service.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CarsController : ControllerBase
{
    private readonly ICarService _carService;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public CarsController(ICarService carService, IWebHostEnvironment env, IConfiguration config)
    {
        _carService = carService;
        _env = env;
        _config = config;
    }

    private string ResolveGatewayWebRoot()
    {
        var configured = _config["SharedWebRoot"];
        if (!string.IsNullOrWhiteSpace(configured)) return configured;

        var siblingGateway = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "Gateway API", "wwwroot"));
        if (Directory.Exists(siblingGateway)) return siblingGateway;

        return _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
    }

    [HttpGet]
    public async Task<IActionResult> GetCars([FromQuery] CarFilterDto filter)
    {
        var res = await _carService.GetCarsAsync(filter);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCarById(int id)
    {
        var res = await _carService.GetCarByIdAsync(id);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("my-listings")]
    public async Task<IActionResult> GetMyListings([FromQuery] int sellerId)
    {
        var res = await _carService.GetMyListingsAsync(sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("upload-image")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null) return BadRequest(new { message = "يرجى اختيار صورة صالحة." });
        await using var stream = file.OpenReadStream();
        var res = await _carService.SaveUploadedImageAsync(stream, file.FileName, file.Length, ResolveGatewayWebRoot());
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost]
    public async Task<IActionResult> CreateListing([FromBody] CarUpsertDto dto, [FromQuery] int sellerId)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var res = await _carService.CreateListingAsync(dto, sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateListing(int id, [FromBody] CarUpsertDto dto, [FromQuery] int sellerId)
    {
        var res = await _carService.UpdateListingAsync(id, dto, sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteListing(int id, [FromQuery] int sellerId)
    {
        var res = await _carService.DeleteListingAsync(id, sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    // Internal endpoints for sibling microservices (Analysis, Message, Auth Dashboard)
    [HttpGet("internal/available")]
    public async Task<IActionResult> GetAvailableInternal([FromQuery] bool includeReserved = true, [FromQuery] int? sellerId = null)
    {
        var res = await _carService.GetInternalAvailableCarsAsync(includeReserved, sellerId);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpPost("internal/batch")]
    public async Task<IActionResult> GetBatchInternal([FromBody] List<int> ids)
    {
        var res = await _carService.GetInternalCarsBatchAsync(ids);
        return StatusCode(res.StatusCode, res.Data);
    }

    [HttpGet("internal/stats")]
    public async Task<IActionResult> GetStatsInternal()
    {
        var res = await _carService.GetInternalStatsAsync();
        return StatusCode(res.StatusCode, res.Data);
    }
}
