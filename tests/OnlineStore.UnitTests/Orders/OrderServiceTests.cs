using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OnlineStore.Contracts.Orders;
using OnlineStore.Data;
using OnlineStore.Orders;
using Xunit;

namespace OnlineStore.UnitTests.Orders;

public class OrderServiceTests
{
    private static readonly Guid Smartphone = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Headphones = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private readonly IDbContextFactory<StoreDbContext> _factory;
    private readonly OrderService _service;
    private readonly Guid _customerId;

    public OrderServiceTests()
    {
        _factory = TestDatabase.Create();
        _service = new OrderService(_factory, NullLogger<OrderService>.Instance);
        _customerId = TestDatabase.FirstCustomerId(_factory);
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsOrder()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 2) });
        var result = await _service.CreateOrderAsync(request);
        Assert.True(result.IsSuccess);
        Assert.Equal(100000m, result.Value!.TotalPrice);
        Assert.Equal(OrderStatuses.New, result.Value.Status);
    }

    [Fact]
    public async Task CreateOrder_ReducesStock()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 3) });
        await _service.CreateOrderAsync(request);
        await using var context = await _factory.CreateDbContextAsync();
        var stock = await context.Products.Where(p => p.Id == Smartphone).Select(p => p.StockQuantity).FirstAsync();
        Assert.Equal(7, stock);
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_ReturnsError()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Headphones, 5) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_NonExistingProduct_ReturnsError()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Guid.NewGuid(), 1) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_EmptyItems_ReturnsError()
    {
        var result = await _service.CreateOrderAsync(new CreateOrderRequest(_customerId, new List<OrderItemRequest>()));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CancelOrder_ReturnsStock()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 4) });
        var created = await _service.CreateOrderAsync(request);
        var result = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Cancelled);
        Assert.True(result.IsSuccess);
        await using var context = await _factory.CreateDbContextAsync();
        var stock = await context.Products.Where(p => p.Id == Smartphone).Select(p => p.StockQuantity).FirstAsync();
        Assert.Equal(10, stock);
    }

    [Fact]
    public async Task ChangeStatus_SkippingStep_ReturnsError()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 1) });
        var created = await _service.CreateOrderAsync(request);
        var result = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Delivered);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task ChangeStatus_NextStep_ChangesStatus()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 1) });
        var created = await _service.CreateOrderAsync(request);
        var result = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Processing);
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatuses.Processing, result.Value!.Status);
    }

    // Новые тесты по issue #1
    [Fact]
    public async Task CreateOrder_DuplicatePositions_MergesAndChecksTotalStock()
    {
        
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 6), new(Smartphone, 6) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_ZeroQuantity_ReturnsError()
    {
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 0) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_SecondProductMissing_NoPartialWrite()
    {
        
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 2), new(Guid.NewGuid(), 1) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);

        await using var context = await _factory.CreateDbContextAsync();
        var stock = await context.Products.Where(p => p.Id == Smartphone).Select(p => p.StockQuantity).FirstAsync();
        Assert.Equal(10, stock); 
    }

    [Fact]
    public async Task CancelOrder_Twice_ReturnsStockOnce()
    {
        var created = await _service.CreateOrderAsync(new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 4) }));
        Assert.True(created.IsSuccess);

        var firstCancel = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Cancelled);
        Assert.True(firstCancel.IsSuccess);

        // Вторая отмена того же заказа должна отказать
        var secondCancel = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Cancelled);
        Assert.False(secondCancel.IsSuccess);

        // Остаток вернулся ровно один раз (было 10, заказали 4, вернулось 4)
        await using var context = await _factory.CreateDbContextAsync();
        var stock = await context.Products.Where(p => p.Id == Smartphone).Select(p => p.StockQuantity).FirstAsync();
        Assert.Equal(10, stock);
    }
    [Fact]
    public async Task CreateOrder_ExactStockQuantity_Succeeds()
    {
        // Остаток 10, заказываем ровно 10 — должно пройти
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 10) });
        var result = await _service.CreateOrderAsync(request);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_OneMoreThanStock_ReturnsError()
    {
        // Остаток 10, заказываем 11 — должно отказать
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 11) });
        var result = await _service.CreateOrderAsync(request);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task CancelOrder_ReturnsStockToOriginal()
    {
        // Создаём заказ, отменяем, остаток должен вернуться к исходному
        var request = new CreateOrderRequest(_customerId, new List<OrderItemRequest> { new(Smartphone, 5) });
        var created = await _service.CreateOrderAsync(request);
        Assert.True(created.IsSuccess);

        var result = await _service.ChangeStatusAsync(created.Value!.Id, OrderStatuses.Cancelled);
        Assert.True(result.IsSuccess);

        await using var context = await _factory.CreateDbContextAsync();
        var stock = await context.Products.Where(p => p.Id == Smartphone).Select(p => p.StockQuantity).FirstAsync();
        Assert.Equal(10, stock);
    }
}
