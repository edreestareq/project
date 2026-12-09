using Notification_Service.API.Extensions;
using Notification_Service.DAL.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNotificationServiceDependencies(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { service = "Notification Service", status = "Healthy" }));
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
