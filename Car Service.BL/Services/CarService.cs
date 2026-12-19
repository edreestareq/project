using Car_Service.BL.Common;
using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Services;

public class CarService : ICarService
{
    private readonly ICarRepository _repo;
    private readonly IServiceIntegrationClient _integration;

    public CarService(ICarRepository repo, IServiceIntegrationClient integration)
    {
        _repo = repo;
        _integration = integration;
    }

    private async Task HydrateCarsAsync(IEnumerable<Car> cars)
    {
        var list = cars.ToList();
        if (list.Count == 0) return;

        var userIds = list.Select(c => c.SellerId)
            .Concat(list.SelectMany(c => c.Reviews.Select(r => r.BuyerId)))
            .Distinct();

        var users = await _integration.GetUsersMapAsync(userIds);
        foreach (var c in list)
        {
            if (users.TryGetValue(c.SellerId, out var seller)) c.Seller = seller;
            foreach (var r in c.Reviews)
            {
                if (users.TryGetValue(r.BuyerId, out var buyer)) r.Buyer = buyer;
            }
        }
    }

    private static string? ValidateCarUpsert(CarUpsertDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Brand))
            return "Brand is required.";
        if (string.IsNullOrWhiteSpace(dto.Model))
            return "Model is required.";

        var maxYear = DateTime.UtcNow.Year + 1;
        if (dto.Year < CarUpsertDto.MinModelYear || dto.Year > maxYear)
            return $"Year must be between {CarUpsertDto.MinModelYear} and {maxYear}.";

        if (dto.Price <= 0 || dto.Price > CarUpsertDto.MaxVehiclePrice)
            return $"Price must be greater than 0 and at most {CarUpsertDto.MaxVehiclePrice:N0}.";

        if (dto.Mileage < 0 || dto.Mileage > CarUpsertDto.MaxVehicleMileage)
            return $"Mileage must be between 0 and {CarUpsertDto.MaxVehicleMileage:N0}.";

        if (dto.RangePerCharge.HasValue && dto.RangePerCharge.Value < 0)
            return "RangePerCharge cannot be negative.";

        return null;
    }

    public async Task<ServiceResult> GetCarsAsync(CarFilterDto filter)
    {
        if (filter.Page < 1 || filter.Page > 100_000)
            return ServiceResult.BadRequest("Page must be between 1 and 100000.");
        if (filter.PageSize < 1 || filter.PageSize > 100)
            return ServiceResult.BadRequest("PageSize must be between 1 and 100.");

        var (total, items) = await _repo.GetMarketplaceCarsAsync(filter);
        await HydrateCarsAsync(items);
        return ServiceResult.Ok(new
        {
            Total = total,
            Page = filter.Page,
            PageSize = filter.PageSize,
            Data = items
        });
    }

    public async Task<ServiceResult> GetCarByIdAsync(int id)
    {
        var car = await _repo.GetCarByIdAsync(id);
        if (car == null) return ServiceResult.NotFound("Vehicle listing unavailable.");
        await HydrateCarsAsync(new[] { car });
        return ServiceResult.Ok(car);
    }

    public async Task<ServiceResult> GetMyListingsAsync(int sellerId)
    {
        var listings = await _repo.GetSellerListingsAsync(sellerId);
        await HydrateCarsAsync(listings);
        return ServiceResult.Ok(listings);
    }

    public async Task<ServiceResult> SaveUploadedImageAsync(Stream fileStream, string fileName, long length, string webRootPath)
    {
        if (fileStream == null || length == 0)
            return ServiceResult.BadRequest("يرجى اختيار صورة صالحة.");

        if (length > 10 * 1024 * 1024)
            return ServiceResult.BadRequest("حجم الصورة يتجاوز الحد المسموح (10MB).");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowed.Contains(ext))
            return ServiceResult.BadRequest("صيغة الصورة غير مدعومة. استخدم JPG أو PNG أو WEBP.");

        var uploadsDir = Path.Combine(webRootPath, "uploads", "cars");
        Directory.CreateDirectory(uploadsDir);

        var savedName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsDir, savedName);

        await using (var outStream = new FileStream(filePath, FileMode.Create))
        {
            await fileStream.CopyToAsync(outStream);
        }

        return ServiceResult.Ok(new { url = $"/uploads/cars/{savedName}" });
    }

    private static string OrDefault(string? value, string fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    public async Task<ServiceResult> CreateListingAsync(CarUpsertDto dto, int sellerId)
    {
        var validationError = ValidateCarUpsert(dto);
        if (validationError != null)
            return ServiceResult.BadRequest(validationError);

        var seller = await _integration.GetUserAsync(sellerId);
        if (seller == null || seller.Role != "Seller")
            return ServiceResult.Forbidden("Only registered Seller accounts can create vehicle listings.");

        var car = new Car
        {
            SellerId = sellerId,
            Brand = dto.Brand.Trim(),
            Model = dto.Model.Trim(),
            Year = dto.Year,
            Price = dto.Price,
            Mileage = dto.Mileage,
            FuelType = OrDefault(dto.FuelType, "Petrol"),
            Transmission = OrDefault(dto.Transmission, "Automatic"),
            Color = OrDefault(dto.Color, "Not specified"),
            Location = OrDefault(dto.Location, "Amman, Jordan"),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? string.Empty : dto.Description.Trim(),
            DriveTrain = string.IsNullOrWhiteSpace(dto.DriveTrain) ? null : dto.DriveTrain.Trim(),
            BatteryCapacity = dto.BatteryCapacity,
            ChargingType = dto.ChargingType,
            RangePerCharge = dto.RangePerCharge,
            EngineSize = string.IsNullOrWhiteSpace(dto.EngineSize) ? null : dto.EngineSize.Trim(),
            FuelConsumption = dto.FuelConsumption,
            HybridMode = dto.HybridMode,
            KeyFeatures = dto.KeyFeatures != null && dto.KeyFeatures.Count > 0 ? string.Join(", ", dto.KeyFeatures) : null,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        if (dto.Images != null)
        {
            for (int i = 0; i < dto.Images.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(dto.Images[i]))
                {
                    car.Images.Add(new CarImage
                    {
                        ImageUrl = dto.Images[i].Trim(),
                        IsPrimary = i == 0
                    });
                }
            }
        }

        await _repo.AddCarAsync(car);
        car.Seller = seller;

        await _integration.SendNotificationAsync(1, "New Listing Awaiting Review",
            $"{car.Year} {car.Brand} {car.Model} submitted by {seller.FullName}.", "Listing");

        return ServiceResult.Created(car);
    }

    public async Task<ServiceResult> UpdateListingAsync(int id, CarUpsertDto dto, int sellerId)
    {
        var validationError = ValidateCarUpsert(dto);
        if (validationError != null)
            return ServiceResult.BadRequest(validationError);

        var car = await _repo.GetCarByIdAsync(id);
        if (car == null) return ServiceResult.NotFound("Listing not found.");

        if (car.SellerId != sellerId)
        {
            var user = await _integration.GetUserAsync(sellerId);
            if (user == null || user.Role != "Admin")
                return ServiceResult.Forbidden("Not authorized to update this listing.");
        }

        car.Brand = dto.Brand.Trim();
        car.Model = dto.Model.Trim();
        car.Year = dto.Year;
        car.Price = dto.Price;
        car.Mileage = dto.Mileage;
        car.FuelType = OrDefault(dto.FuelType, car.FuelType ?? "Petrol");
        car.Transmission = OrDefault(dto.Transmission, car.Transmission ?? "Automatic");
        car.Color = OrDefault(dto.Color, car.Color ?? "Not specified");
        car.Location = OrDefault(dto.Location, car.Location ?? "Amman, Jordan");
        car.Description = dto.Description?.Trim() ?? string.Empty;
        car.DriveTrain = dto.DriveTrain ?? car.DriveTrain;

        if (dto.Images != null && dto.Images.Count > 0)
        {
            await _repo.ReplaceCarImagesAsync(car, dto.Images);
        }
        else
        {
            await _repo.SaveChangesAsync();
        }

        return ServiceResult.Ok(car);
    }

    public async Task<ServiceResult> DeleteListingAsync(int id, int sellerId)
    {
        var car = await _repo.GetCarByIdAsync(id);
        if (car == null) return ServiceResult.NotFound("Listing not found.");

        if (car.SellerId != sellerId)
        {
            var user = await _integration.GetUserAsync(sellerId);
            if (user == null || user.Role != "Admin")
                return ServiceResult.Forbidden("Not authorized to delete this listing.");
        }

        await _repo.DeleteCarAsync(car);
        return ServiceResult.Ok(new { success = true, message = "Listing removed successfully." });
    }

    public async Task<ServiceResult> GetAdminListingsAsync(string? status)
    {
        var listings = await _repo.GetAdminListingsAsync(status);
        await HydrateCarsAsync(listings);
        return ServiceResult.Ok(listings);
    }

    public async Task<ServiceResult> ModerateListingAsync(int id, ListingModerationDto dto)
    {
        var car = await _repo.GetCarByIdAsync(id);
        if (car == null) return ServiceResult.NotFound("Listing not found.");

        var action = (dto.Action ?? string.Empty).Trim().ToLower();
        if (action != "approve" && action != "reject" && action != "archive")
            return ServiceResult.BadRequest("Unsupported moderation action.");

        if (action == "approve" && !dto.Reviewed)
            return ServiceResult.BadRequest("يجب مراجعة بيانات الإعلان وصوره بالكامل قبل الموافقة عليه.");

        if (action == "reject" && (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length < 5))
            return ServiceResult.BadRequest("سبب الرفض مطلوب (5 أحرف على الأقل).");

        car.Status = action switch
        {
            "approve" => "Available",
            "reject" => "Rejected",
            _ => "Archived"
        };
        car.RejectionReason = action == "approve" ? null : dto.Reason?.Trim();

        await _repo.SaveChangesAsync();

        await _integration.SendNotificationAsync(
            car.SellerId,
            action == "approve" ? "Listing Approved!" : "Listing Update Required",
            action == "approve"
                ? $"Your listing for {car.Year} {car.Brand} {car.Model} is now live on the marketplace."
                : $"Your listing was rejected: {car.RejectionReason ?? "Policy violation."}",
            "Listing");

        await _integration.AppendAdminLogAsync(
            action == "approve" ? "Approve Listing" : "Reject Listing",
            $"Car #{car.Id} ({car.Year} {car.Brand} {car.Model})",
            action == "approve" ? "Admin reviewed all details and images before approval." : car.RejectionReason ?? string.Empty);

        return ServiceResult.Ok(new { success = true, status = car.Status, message = $"Listing marked as {car.Status}." });
    }

    public async Task<ServiceResult> GetInternalAvailableCarsAsync(bool includeReserved, int? sellerId)
    {
        var cars = await _repo.GetAvailableCarsForAiAsync(includeReserved, sellerId);
        await HydrateCarsAsync(cars);
        return ServiceResult.Ok(cars);
    }

    public async Task<ServiceResult> GetInternalCarsBatchAsync(List<int> ids)
    {
        var cars = await _repo.GetCarsByIdsAsync(ids);
        await HydrateCarsAsync(cars);
        return ServiceResult.Ok(cars);
    }

    public async Task<ServiceResult> GetInternalStatsAsync()
    {
        var (active, pending, reports, clearances) = await _repo.GetStatsAsync();
        return ServiceResult.Ok(new
        {
            activeListings = active,
            pendingListings = pending,
            pendingReports = reports,
            pendingClearances = clearances
        });
    }
}
