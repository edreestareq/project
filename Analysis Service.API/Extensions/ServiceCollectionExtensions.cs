using System.Text;
using Analysis_Service.BL.Interfaces;
using Analysis_Service.BL.Services;
using Analysis_Service.DAL.Context;
using Analysis_Service.DAL.Repositories.Implementation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Analysis_Service.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAnalysisServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        var conn = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=Karajak_AnalysisDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddDbContext<AnalysisDbContext>(options => options.UseSqlServer(conn));

        services.AddHttpClient<IAiService, GeminiAiService>();
        services.AddHttpClient();
        services.AddScoped<IAnalysisRepository, AnalysisRepository>();
        services.AddScoped<IAiQueryService, AiQueryService>();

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
