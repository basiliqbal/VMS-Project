using CloudWms.Application.Contracts;
using CloudWms.Application.Services;
using CloudWms.Infrastructure;
using CloudWms.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowAnyOrigin());
});
builder.Services.AddCloudWmsPersistence(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CloudWmsDbContext>();
    await DatabaseInitializer.InitializeAsync(dbContext);
}

app.UseCors();

app.MapGet("/", () => Results.Redirect("/api/health"));

app.MapGet("/api/health", () => Results.Ok(new
{
    service = "CloudWms.Api",
    status = "ok",
    timestamp = DateTimeOffset.UtcNow,
    capabilities = new[]
    {
        "fifo-pick-suggestions",
        "blind-receiving",
        "bin-transfers",
        "damage-tracking",
        "audit-trail"
    }
}));

app.MapGet("/api/dashboard", (IWarehouseService service) =>
    Results.Ok(service.GetDashboardSummary()));

app.MapGet("/api/inventory", (IWarehouseService service) =>
    Results.Ok(service.GetInventory()));

app.MapGet("/api/audit-trail", (IWarehouseService service) =>
    Results.Ok(service.GetAuditTrail()));

app.MapPost("/api/receiving", (ReceiveInventoryRequest request, IWarehouseService service) =>
{
    try
    {
        return Results.Created("/api/inventory", service.ReceiveInventory(request));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/api/transfers", (TransferInventoryRequest request, IWarehouseService service) =>
{
    try
    {
        return Results.Ok(service.TransferInventory(request));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/api/inventory/status", (MarkInventoryStatusRequest request, IWarehouseService service) =>
{
    try
    {
        return Results.Ok(service.MarkInventoryStatus(request));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/api/picks/suggest", (PickRequest request, IWarehouseService service) =>
{
    try
    {
        return Results.Ok(service.GetPickSuggestion(request));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();
