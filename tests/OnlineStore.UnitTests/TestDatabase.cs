using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Data;

namespace OnlineStore.UnitTests;

public static class TestDatabase
{
    public static IDbContextFactory<StoreDbContext> Create()
    {
        var services = new ServiceCollection();
        var name = Guid.NewGuid().ToString();
        services.AddDbContextFactory<StoreDbContext>(options => options.UseInMemoryDatabase(name));
        var factory = services.BuildServiceProvider().GetRequiredService<IDbContextFactory<StoreDbContext>>();
        DatabaseInitializer.InitializeAsync(factory).GetAwaiter().GetResult();
        return factory;
    }

    public static Guid FirstCustomerId(IDbContextFactory<StoreDbContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Customers.OrderBy(c => c.FullName).Select(c => c.Id).First();
    }
}
