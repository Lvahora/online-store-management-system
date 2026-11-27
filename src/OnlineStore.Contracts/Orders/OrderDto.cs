namespace OnlineStore.Contracts.Orders;

public record OrderDto(
    Guid Id,
    int Number,
    Guid CustomerId,
    string CustomerName,
    DateTime CreatedAt,
    decimal TotalPrice,
    string Status,
    IReadOnlyList<OrderItemDto> Items
);

public record OrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal Price
);
