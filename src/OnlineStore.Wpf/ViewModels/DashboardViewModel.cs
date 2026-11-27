using System.Collections.ObjectModel;
using System.Globalization;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Statistics;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class StatCard
{
    public StatCard(string title, string value, string change, bool isPositive)
    {
        Title = title;
        Value = value;
        Change = change;
        IsPositive = isPositive;
    }

    public string Title { get; }
    public string Value { get; }
    public string Change { get; }
    public bool IsPositive { get; }
}

public class RankedProduct
{
    public RankedProduct(string name, string revenue, string quantity, double fraction)
    {
        Name = name;
        Revenue = revenue;
        Quantity = quantity;
        Fraction = fraction;
    }

    public string Name { get; }
    public string Revenue { get; }
    public string Quantity { get; }
    public double Fraction { get; }
}

public class DashboardViewModel : ObservableObject, IPage
{
    private const int Days = 30;

    private readonly IStatisticsService _statistics;
    private readonly IOrderService _orders;
    private IReadOnlyList<DailyRevenueDto> _daily = Array.Empty<DailyRevenueDto>();
    private string _total = string.Empty;

    public DashboardViewModel(IStatisticsService statistics, IOrderService orders)
    {
        _statistics = statistics;
        _orders = orders;
    }

    public string PeriodTitle => "Последние 30 дней";

    public string PeriodRange
    {
        get
        {
            var culture = CultureInfo.GetCultureInfo("ru-RU");
            var today = DateTime.Today;
            var start = today.AddDays(-Days + 1);
            return $"{start.ToString("d MMM", culture)} – {today.ToString("d MMM yyyy", culture)}";
        }
    }

    public ObservableCollection<StatCard> Cards { get; } = new();
    public ObservableCollection<RankedProduct> TopProducts { get; } = new();
    public ObservableCollection<LowStockDto> LowStock { get; } = new();
    public ObservableCollection<OrderDto> RecentOrders { get; } = new();

    public IReadOnlyList<DailyRevenueDto> Daily
    {
        get => _daily;
        private set => SetField(ref _daily, value);
    }

    public string Total
    {
        get => _total;
        private set => SetField(ref _total, value);
    }

    public async Task LoadAsync()
    {
        var data = await _statistics.GetDashboardAsync(Days);
        var recent = await _orders.GetOrdersAsync(null, null);

        Cards.Clear();
        Cards.Add(Card("Выручка", Format.Money(data.Revenue), data.Revenue, data.PreviousRevenue));
        Cards.Add(Card("Заказы", data.OrdersCount.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")), data.OrdersCount, data.PreviousOrdersCount));
        Cards.Add(Card("Средний чек", Format.Money(Math.Round(data.AverageCheck)), data.AverageCheck, data.PreviousAverageCheck));
        Cards.Add(Card("Новые клиенты", data.NewCustomers.ToString(), data.NewCustomers, data.PreviousNewCustomers));

        Daily = data.DailyRevenue;
        Total = Format.Money(data.Revenue);

        var max = data.TopProducts.Count == 0 ? 1 : data.TopProducts.Max(t => t.Revenue);
        TopProducts.Clear();
        foreach (var top in data.TopProducts)
        {
            TopProducts.Add(new RankedProduct(top.Name, Format.Money(top.Revenue), $"{top.Quantity} шт.", (double)(top.Revenue / max) * 100));
        }

        LowStock.Clear();
        foreach (var item in data.LowStock.Take(5))
        {
            LowStock.Add(item);
        }

        RecentOrders.Clear();
        foreach (var order in recent.Take(6))
        {
            RecentOrders.Add(order);
        }
    }

    private static StatCard Card(string title, string value, decimal current, decimal previous)
    {
        var text = previous == 0
            ? "нет данных за прошлые 30 дней"
            : $"{Format.Percent(current, previous)} к предыдущим 30 дням";
        return new StatCard(title, value, text, current >= previous);
    }
}
