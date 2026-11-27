namespace OnlineStore.Contracts.Statistics;

public record DashboardDto(
    decimal Revenue,
    decimal PreviousRevenue,
    int OrdersCount,
    int PreviousOrdersCount,
    decimal AverageCheck,
    decimal PreviousAverageCheck,
    int NewCustomers,
    int PreviousNewCustomers,
    IReadOnlyList<DailyRevenueDto> DailyRevenue,
    IReadOnlyList<TopProductDto> TopProducts,
    IReadOnlyList<LowStockDto> LowStock
);

public record DailyRevenueDto(
    DateTime Date,
    decimal Amount
);

public record TopProductDto(
    string Name,
    int Quantity,
    decimal Revenue
);

public record LowStockDto(
    string Name,
    int StockQuantity
);
