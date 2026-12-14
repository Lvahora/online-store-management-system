using Microsoft.EntityFrameworkCore;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Statistics;
using OnlineStore.Data;

namespace OnlineStore.Orders;

public class StatisticsService : IStatisticsService
{
    private const int LowStockLimit = 5;

    private readonly IDbContextFactory<StoreDbContext> _factory;

    public StatisticsService(IDbContextFactory<StoreDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<DashboardDto> GetDashboardAsync(int days, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);

        var today = DateTime.UtcNow.Date;
        var currentStart = today.AddDays(-days + 1);
        var previousStart = currentStart.AddDays(-days);
        var end = today.AddDays(1);

        var orders = await context.Orders
            .Include(o => o.Items)
            .Where(o => o.CreatedAt >= previousStart && o.CreatedAt < end && o.Status != OrderStatuses.Cancelled)
            .ToListAsync(cancellationToken);

        var current = orders.Where(o => o.CreatedAt >= currentStart).ToList();
        var previous = orders.Where(o => o.CreatedAt < currentStart).ToList();

        var revenue = current.Sum(o => o.TotalPrice);
        var previousRevenue = previous.Sum(o => o.TotalPrice);

        var daily = Enumerable.Range(0, days)
            .Select(i => currentStart.AddDays(i))
            .Select(date => new DailyRevenueDto(date, current.Where(o => o.CreatedAt.Date == date).Sum(o => o.TotalPrice)))
            .ToList();

        var top = current
            .SelectMany(o => o.Items)
            .GroupBy(i => i.ProductId)
            .Select(g => new TopProductDto(g.First().ProductName, g.Sum(i => i.Quantity), g.Sum(i => i.Quantity * i.Price)))
            .OrderByDescending(t => t.Revenue)
            .Take(5)
            .ToList();

        var lowStock = await context.Products
            .Where(p => p.StockQuantity <= LowStockLimit)
            .OrderBy(p => p.StockQuantity)
            .ThenBy(p => p.Name)
            .Select(p => new LowStockDto(p.Name, p.StockQuantity))
            .ToListAsync(cancellationToken);

        var newCustomers = await context.Customers.CountAsync(c => c.CreatedAt >= currentStart && c.CreatedAt < end, cancellationToken);
        var previousNewCustomers = await context.Customers.CountAsync(c => c.CreatedAt >= previousStart && c.CreatedAt < currentStart, cancellationToken);

        return new DashboardDto(
            revenue,
            previousRevenue,
            current.Count,
            previous.Count,
            current.Count == 0 ? 0 : revenue / current.Count,
            previous.Count == 0 ? 0 : previousRevenue / previous.Count,
            newCustomers,
            previousNewCustomers,
            daily,
            top,
            lowStock);
    }
}
