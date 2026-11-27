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
    private readonly HttpClient _client;
    private readonly Guid _customerId;

    public OrderIntegrationTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<StoreDbContext>>();
        using var context = dbFactory.CreateDbContext();
        _customerId = context.Customers.Select(c => c.Id).First();
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsOk()
    {
        var request = new CreateOrderRequest(
            _customerId,
            new List<OrderItemRequest>
            {
                new(Guid.Parse("11111111-1111-1111-1111-111111111111"), 1)
            });

        var response = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);
        Assert.Equal(50000m, order!.TotalPrice);
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest(
            _customerId,
            new List<OrderItemRequest>
            {
                new(Guid.Parse("33333333-3333-3333-3333-333333333333"), 10)
            });

        var response = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { Login = "admin", Password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                var descriptors = services
                    .Where(d => d.ServiceType.GenericTypeArguments.Contains(typeof(StoreDbContext)) || d.ServiceType == typeof(DbContextOptions))
                    .ToList();
                foreach (var descriptor in descriptors)
                {
                    services.Remove(descriptor);
                }

                var name = Guid.NewGuid().ToString();
                services.AddDbContextFactory<StoreDbContext>(options => options.UseInMemoryDatabase(name));
            });
        }
    }
}
