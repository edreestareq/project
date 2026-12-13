using System.Text.Json.Serialization;
using Car_Service.API.Extensions;
using Car_Service.DAL.Context;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCarServiceDependencies(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CarDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw(@"
        IF COL_LENGTH('dbo.Bookings', 'PurchaseMode') IS NULL
        BEGIN
            ALTER TABLE [dbo].[Bookings] ADD [PurchaseMode] NVARCHAR(20) NOT NULL CONSTRAINT [DF_Bookings_PurchaseMode] DEFAULT N'Standard';
        END;
        DELETE FROM [dbo].[Cars] WHERE [Price] <= 0 OR [Mileage] < 0 OR [Year] < 1900 OR [Year] > 2100;
        UPDATE [dbo].[Bookings] SET [BookingStatus] = N'Pending' WHERE [BookingStatus] NOT IN (N'Pending', N'Approved', N'Cancelled', N'Completed');
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Cars_Price_Positive')
            ALTER TABLE [dbo].[Cars] ADD CONSTRAINT [CK_Cars_Price_Positive] CHECK ([Price] > 0);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Cars_Mileage_NonNegative')
            ALTER TABLE [dbo].[Cars] ADD CONSTRAINT [CK_Cars_Mileage_NonNegative] CHECK ([Mileage] >= 0);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Cars_Year_Valid')
            ALTER TABLE [dbo].[Cars] ADD CONSTRAINT [CK_Cars_Year_Valid] CHECK ([Year] >= 1900 AND [Year] <= 2100);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Bookings_Status_Valid')
            ALTER TABLE [dbo].[Bookings] ADD CONSTRAINT [CK_Bookings_Status_Valid] CHECK ([BookingStatus] IN (N'Pending', N'Approved', N'Cancelled', N'Completed'));
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Bookings_PurchaseMode_Valid')
            ALTER TABLE [dbo].[Bookings] ADD CONSTRAINT [CK_Bookings_PurchaseMode_Valid] CHECK ([PurchaseMode] IN (N'Standard', N'Instant'));
    ");
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { service = "Car Service", status = "Healthy" }));
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
