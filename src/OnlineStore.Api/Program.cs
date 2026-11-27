using Microsoft.EntityFrameworkCore;
using OnlineStore.Auth;
using OnlineStore.Catalog;
using OnlineStore.Contracts.Auth;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Products;
using OnlineStore.Data;
using OnlineStore.Orders;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Не задана строка подключения Default");

builder.Services.AddStoreDatabase(connectionString);
builder.Services.AddCatalogModule();
builder.Services.AddOrdersModule();
builder.Services.AddAuthModule();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<StoreDbContext>>();
    await DatabaseInitializer.InitializeAsync(factory);
}

app.MapGet("/api/products", async (string? search, Guid? categoryId, IProductService productService, CancellationToken ct) =>
    Results.Ok(await productService.GetProductsAsync(search, categoryId, ct)));

app.MapGet("/api/products/{id}", async (Guid id, IProductService productService, CancellationToken ct) =>
{
    var product = await productService.GetProductAsync(id, ct);
    return product is null ? Results.NotFound() : Results.Ok(product);
});

app.MapGet("/api/orders", async (string? status, string? search, IOrderService orderService, CancellationToken ct) =>
    Results.Ok(await orderService.GetOrdersAsync(status, search, ct)));

app.MapPost("/api/orders", async (CreateOrderRequest request, IOrderService orderService, CancellationToken ct) =>
{
    var result = await orderService.CreateOrderAsync(request, ct);
    return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
});

app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService, CancellationToken ct) =>
{
    var result = await authService.LoginAsync(request.Login, request.Password, ct);
    return result.IsSuccess ? Results.Ok(result.Value) : Results.Unauthorized();
});

app.Run();

public record LoginRequest(string Login, string Password);

public partial class Program
{
}
