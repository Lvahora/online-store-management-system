using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OnlineStore.Auth;
using OnlineStore.Catalog;
using OnlineStore.Contracts.Auth;
using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Products;
using OnlineStore.Contracts.Statistics;
using OnlineStore.Data;
using OnlineStore.Orders;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddStoreDatabase(builder.Configuration.GetConnectionString("Default")!);
builder.Services.AddCatalogModule();
builder.Services.AddOrdersModule();
builder.Services.AddAuthModule();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true
    };
});
builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly", p => p.RequireRole(UserRoles.Admin)));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<StoreDbContext>>();
    await DatabaseInitializer.InitializeAsync(factory);
}

app.UseExceptionHandler(a => a.Run(async ctx =>
{
    ctx.Response.StatusCode = 500;
    await ctx.Response.WriteAsJsonAsync(new { error = "Внутренняя ошибка сервера" });
}));
app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/auth/login", async (LoginRequest req, IAuthService auth, IConfiguration cfg, CancellationToken ct) =>
{
    var result = await auth.LoginAsync(req.Login, req.Password, ct);
    if (!result.IsSuccess) return Results.Unauthorized();
    var u = result.Value!;
    var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Login), new Claim(ClaimTypes.Role, u.Role) };
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
    var token = new JwtSecurityToken(cfg["Jwt:Issuer"], cfg["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), user = u });
});

app.MapGet("/api/products", async (string? search, Guid? categoryId, IProductService s, CancellationToken ct) => Results.Ok(await s.GetProductsAsync(search, categoryId, ct))).RequireAuthorization();
app.MapGet("/api/products/{id}", async (Guid id, IProductService s, CancellationToken ct) => { var p = await s.GetProductAsync(id, ct); return p is null ? Results.NotFound() : Results.Ok(p); }).RequireAuthorization();
app.MapPost("/api/products", async (SaveProductRequest req, IProductService s, CancellationToken ct) => { var r = await s.SaveProductAsync(req, ct); return r.IsSuccess ? Results.Ok(r.Value) : Results.BadRequest(r.Error); }).RequireAuthorization("AdminOnly");
app.MapDelete("/api/products/{id}", async (Guid id, IProductService s, CancellationToken ct) => { var r = await s.DeleteProductAsync(id, ct); return r.IsSuccess ? Results.Ok() : Results.BadRequest(r.Error); }).RequireAuthorization("AdminOnly");
app.MapGet("/api/categories", async (IProductService s, CancellationToken ct) => Results.Ok(await s.GetCategoriesAsync(ct))).RequireAuthorization();

app.MapGet("/api/orders", async (string? status, string? search, IOrderService s, CancellationToken ct) => Results.Ok(await s.GetOrdersAsync(status, search, ct))).RequireAuthorization();
app.MapPost("/api/orders", async (CreateOrderRequest req, IOrderService s, CancellationToken ct) => { var r = await s.CreateOrderAsync(req, ct); return r.IsSuccess ? Results.Ok(r.Value) : Results.BadRequest(r.Error); }).RequireAuthorization();
app.MapPost("/api/orders/{id}/status", async (Guid id, StatusRequest req, IOrderService s, CancellationToken ct) => { var r = await s.ChangeStatusAsync(id, req.Status, ct); return r.IsSuccess ? Results.Ok(r.Value) : Results.BadRequest(r.Error); }).RequireAuthorization();

app.MapGet("/api/customers", async (string? search, ICustomerService s, CancellationToken ct) => Results.Ok(await s.GetCustomersAsync(search, ct))).RequireAuthorization();
app.MapPost("/api/customers", async (SaveCustomerRequest req, ICustomerService s, CancellationToken ct) => { var r = await s.SaveCustomerAsync(req, ct); return r.IsSuccess ? Results.Ok(r.Value) : Results.BadRequest(r.Error); }).RequireAuthorization();
app.MapDelete("/api/customers/{id}", async (Guid id, ICustomerService s, CancellationToken ct) => { var r = await s.DeleteCustomerAsync(id, ct); return r.IsSuccess ? Results.Ok() : Results.BadRequest(r.Error); }).RequireAuthorization("AdminOnly");
app.MapGet("/api/dashboard", async (int days, IStatisticsService s, CancellationToken ct) => Results.Ok(await s.GetDashboardAsync(days == 0 ? 30 : days, ct))).RequireAuthorization();
app.Run();

public record LoginRequest(string Login, string Password);
public record StatusRequest(string Status);
public partial class Program { }
