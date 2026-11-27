using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Statistics;

namespace OnlineStore.Orders;

public static class OrdersServiceCollectionExtensions
{
    public static IServiceCollection AddOrdersModule(this IServiceCollection services)
    {
        services.AddSingleton<IOrderService, OrderService>();
        services.AddSingleton<ICustomerService, CustomerService>();
        services.AddSingleton<IStatisticsService, StatisticsService>();
        return services;
    }
}
