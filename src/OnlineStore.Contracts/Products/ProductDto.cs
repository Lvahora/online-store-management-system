namespace OnlineStore.Contracts.Products;

public record ProductDto(
    Guid Id,
    string Name,
    Guid CategoryId,
    string Category,
    decimal Price,
    int StockQuantity
);

public record CategoryDto(
    Guid Id,
    string Name
);

public record SaveProductRequest(
    Guid? Id,
    string Name,
    Guid CategoryId,
    decimal Price,
    int StockQuantity
);
