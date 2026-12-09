using System.Text;
using Gateway_API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

var jwtKey = builder.Configuration["Jwt:Key"] ?? "KARAJAK_SUPER_SECRET_SECURITY_KEY_2026_AUTOMART_AI_AMMAN_JORDAN_UNIVERSITY";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

builder.Services.AddOcelot(builder.Configuration);
builder.Services.AddHostedService<MicroservicesOrchestratorService>();

var app = builder.Build();

app.UseCors("AllowAll");

var defaultFilesOptions = new DefaultFilesOptions();
defaultFilesOptions.DefaultFileNames.Clear();
defaultFilesOptions.DefaultFileNames.Add("auth-portal.html");
app.UseDefaultFiles(defaultFilesOptions);
app.UseStaticFiles();

// Route all /api/* requests through Ocelot API Gateway to the 6 microservices
app.MapWhen(
    ctx => ctx.Request.Path.StartsWithSegments("/api"),
    apiApp =>
    {
        apiApp.Use((ctx, next) =>
        {
            ctx.SetEndpoint(null);
            return next();
        });
        apiApp.UseAuthentication();
        apiApp.UseAuthorization();
        apiApp.UseOcelot().GetAwaiter().GetResult();
    });

app.UseRouting();
app.MapGet("/health", () => Results.Ok(new { service = "Gateway API", status = "Healthy" }));
app.MapFallbackToFile("auth-portal.html");

app.Run();
