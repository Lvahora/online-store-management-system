using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineStore.Contracts.Common;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Products;
using OnlineStore.Data;
using OnlineStore.Data.Entities;

namespace OnlineStore.Orders;

public class OrderService : IOrderService
{
    private readonly IDbContextFactory<StoreDbContext> _factory;
    private readonly IProductService _productService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IDbContextFactory<StoreDbContext> factory, IProductService productService, ILogger<OrderService> logger)
    {
        _factory = factory;
        _productService = productService;
        _logger = logger;
    }

    public async Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            _logger.LogError("Запрос на создание заказа не может быть null");
            return ServiceResult<OrderDto>.Fail("Пустой запрос");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            _logger.LogWarning("Заказ должен содержать хотя бы один товар");
            return ServiceResult<OrderDto>.Fail("Добавьте в заказ хотя бы один товар");
        }

        if (request.CustomerId == Guid.Empty)
        {
            _logger.LogWarning("Невалидный ID клиента: {CustomerId}", request.CustomerId);
            return ServiceResult<OrderDto>.Fail("Выберите клиента");
        }

        _logger.LogInformation("Создание заказа для клиента {CustomerId}", request.CustomerId);

        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (customer == null)
        {
            _logger.LogWarning("Клиент {CustomerId} не найден", request.CustomerId);
            return ServiceResult<OrderDto>.Fail("Клиент не найден");
        }

        var lines = new Dictionary<Guid, int>();
        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
            {
                _logger.LogWarning("Некорректное количество товара {ProductId}: {Quantity}", item.ProductId, item.Quantity);
                return ServiceResult<OrderDto>.Fail("Количество товара должно быть больше нуля");
            }

            lines[item.ProductId] = lines.GetValueOrDefault(item.ProductId) + item.Quantity;
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            Customer = customer,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatuses.New
        };

        foreach (var line in lines)
        {
            var product = await _productService.GetProductAsync(line.Key, cancellationToken);
            if (product == null)
            {
                _logger.LogWarning("Товар {ProductId} не найден", line.Key);
                return ServiceResult<OrderDto>.Fail("Товар не найден");
            }

            var hasStock = await _productService.CheckStockAsync(line.Key, line.Value, cancellationToken);
            if (!hasStock)
            {
                _logger.LogWarning("Недостаточно товара {ProductId} на складе. Запрошено: {Quantity}, доступно: {Stock}",
                    line.Key, line.Value, product.StockQuantity);
                return ServiceResult<OrderDto>.Fail($"Недостаточно товара «{product.Name}» на складе, доступно {product.StockQuantity}");
            }

            var entity = await context.Products.FirstAsync(p => p.Id == line.Key, cancellationToken);
            entity.StockQuantity -= line.Value;

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = line.Value,
                Price = product.Price
            });
        }

        order.TotalPrice = order.Items.Sum(i => i.Price * i.Quantity);
        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Заказ {OrderId} создан на сумму {TotalPrice}", order.Id, order.TotalPrice);
        return ServiceResult<OrderDto>.Ok(ToDto(order));
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrdersAsync(string? status, string? search, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var query = context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            query = query.Where(o => o.Customer.FullName.ToLower().Contains(text) || o.Number.ToString().Contains(text));
        }

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(cancellationToken);
        return orders.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<OrderDto>> ChangeStatusAsync(Guid orderId, string status, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var order = await context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order == null)
        {
            return ServiceResult<OrderDto>.Fail("Заказ не найден");
        }

        var allowed = status == OrderStatuses.Cancelled
            ? order.Status is OrderStatuses.New or OrderStatuses.Processing
            : OrderStatuses.Next(order.Status) == status;

        if (!allowed)
        {
            _logger.LogWarning("Недопустимый переход заказа {OrderId}: {From} -> {To}", orderId, order.Status, status);
            return ServiceResult<OrderDto>.Fail("Нельзя перевести заказ в этот статус");
        }

        if (status == OrderStatuses.Cancelled)
        {
            var productIds = order.Items.Select(i => i.ProductId).ToList();
            var products = await context.Products.Where(p => productIds.Contains(p.Id)).ToListAsync(cancellationToken);
            foreach (var item in order.Items)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product != null)
                {
                    product.StockQuantity += item.Quantity;
                }
            }
        }

        order.Status = status;
        await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Заказ {OrderId} переведён в статус {Status}", orderId, status);
        return ServiceResult<OrderDto>.Ok(ToDto(order));
    }

    private static OrderDto ToDto(Order order)
    {
        var items = order.Items
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Quantity, i.Price))
            .ToList();
        return new OrderDto(order.Id, order.Number, order.CustomerId, order.Customer.FullName, order.CreatedAt, order.TotalPrice, order.Status, items);
    }
}
