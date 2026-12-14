using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Contracts.Orders;
using OnlineStore.Data;
using Xunit;

namespace OnlineStore.IntegrationTests;

public class OrderIntegrationTests : IClassFixture<OrderIntegrationTests.ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly Guid _customerId;

    public OrderIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<StoreDbContext>>();
        using var context = dbFactory.CreateDbContext();
        _customerId = context.Customers.Select(c => c.Id).First();
    }

    private async Task<HttpClient> AuthClient(string login = "admin", string pwd = "admin123")
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { Login = login, Password = pwd });
        var body = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    public record LoginResponse(string Token, OnlineStore.Contracts.Auth.UserDto User);

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsOk()
    {
        var client = await AuthClient();
        var req = new CreateOrderRequest(_customerId,
            new List<OrderItemRequest> { new(Guid.Parse("11111111-1111-1111-1111-111111111111"), 1) });
        var resp = await client.PostAsJsonAsync("/api/orders", req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_WithoutToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        var req = new CreateOrderRequest(_customerId,
            new List<OrderItemRequest> { new(Guid.NewGuid(), 1) });
        var resp = await client.PostAsJsonAsync("/api/orders", req);
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AsManager_ReturnsForbidden()
    {
        var client = await AuthClient("manager", "manager123");
        var cats = await client.GetFromJsonAsync<List<OnlineStore.Contracts.Products.CategoryDto>>("/api/categories");
        var resp = await client.PostAsJsonAsync("/api/products",
            new OnlineStore.Contracts.Products.SaveProductRequest(null, "X", cats![0].Id, 100, 1));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { Login = "admin", Password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
    [Fact]
    public async Task Login_CorrectCredentials_ReturnsToken()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { Login = "admin", Password = "admin123" });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.NotEmpty(body!.Token);
    }

    [Fact]
    public async Task CreateOrder_WithToken_ReturnsOk()
    {
        var client = await AuthClient();
        var req = new CreateOrderRequest(_customerId,
            new List<OrderItemRequest> { new(Guid.Parse("11111111-1111-1111-1111-111111111111"), 1) });
        var resp = await client.PostAsJsonAsync("/api/orders", req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
    public class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Jwt:Key", "test_secret_key_at_least_32_characters_long!!");
            builder.UseSetting("Jwt:Issuer", "OnlineStore");
            builder.UseSetting("Jwt:Audience", "OnlineStoreClients");
            builder.ConfigureServices(services =>
            {
                var descriptors = services
                    .Where(d => d.ServiceType.GenericTypeArguments.Contains(typeof(StoreDbContext)) ||
                                d.ServiceType == typeof(DbContextOptions))
                    .ToList();
                foreach (var d in descriptors) services.Remove(d);
                services.AddDbContextFactory<StoreDbContext>(o =>
                    o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            });
        }
    }
}
