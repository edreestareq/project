using Message_Service.API.Extensions;
using Message_Service.DAL.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessageServiceDependencies(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MessageDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { service = "Message Service", status = "Healthy" }));
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
