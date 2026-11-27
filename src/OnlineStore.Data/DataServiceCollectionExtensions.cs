using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace OnlineStore.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddStoreDatabase(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<StoreDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
