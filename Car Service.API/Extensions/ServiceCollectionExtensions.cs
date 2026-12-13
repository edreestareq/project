using System.Text;
using Car_Service.BL.Interfaces;
using Car_Service.BL.Services;
using Car_Service.DAL.Context;
using Car_Service.DAL.Repositories.Implementation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Car_Service.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCarServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        var conn = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=Karajak_CarDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddDbContext<CarDbContext>(options => options.UseSqlServer(conn));

        services.AddHttpClient();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IServiceIntegrationClient, ServiceIntegrationClient>();
        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<ICarService, CarService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IReportService, ReportService>();

        var jwtKey = configuration["Jwt:Key"] ?? "KARAJAK_SUPER_SECRET_SECURITY_KEY_2026_AUTOMART_AI_AMMAN_JORDAN_UNIVERSITY";
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                };
            });

        return services;
    }
}
