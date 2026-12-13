using Microsoft.EntityFrameworkCore;
using Payment_Service.API.Extensions;
using Payment_Service.DAL.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPaymentServiceDependencies(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw(@"
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Payments_BookingId' AND object_id = OBJECT_ID('dbo.Payments'))
        BEGIN
            CREATE UNIQUE INDEX [IX_Payments_BookingId] ON [dbo].[Payments]([BookingId]);
        END;
    ");
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { service = "Payment Service", status = "Healthy" }));
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
