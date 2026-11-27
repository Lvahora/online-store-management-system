using Microsoft.EntityFrameworkCore;
using OnlineStore.Contracts.Auth;
using OnlineStore.Contracts.Orders;
using OnlineStore.Data.Entities;

namespace OnlineStore.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IDbContextFactory<StoreDbContext> factory, CancellationToken cancellationToken = default)
    {
        await using var context = await factory.CreateDbContextAsync(cancellationToken);
        await context.Database.EnsureCreatedAsync(cancellationToken);

        if (await context.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var categories = new[]
        {
            new Category { Id = Guid.NewGuid(), Name = "Электроника" },
            new Category { Id = Guid.NewGuid(), Name = "Аксессуары" },
            new Category { Id = Guid.NewGuid(), Name = "Дом и кухня" },
            new Category { Id = Guid.NewGuid(), Name = "Спорт" },
            new Category { Id = Guid.NewGuid(), Name = "Книги" }
        };
        context.Categories.AddRange(categories);

        var products = new[]
        {
            NewProduct("11111111-1111-1111-1111-111111111111", "Смартфон", categories[0], 50000, 10),
            NewProduct("22222222-2222-2222-2222-222222222222", "Ноутбук", categories[0], 80000, 5),
            NewProduct("33333333-3333-3333-3333-333333333333", "Наушники", categories[1], 5000, 0),
            NewProduct(null, "Планшет", categories[0], 35000, 8),
            NewProduct(null, "Умные часы", categories[0], 12000, 14),
            NewProduct(null, "Чехол для смартфона", categories[1], 900, 60),
            NewProduct(null, "Зарядное устройство", categories[1], 1500, 3),
            NewProduct(null, "Кофемашина", categories[2], 24000, 6),
            NewProduct(null, "Электрический чайник", categories[2], 2900, 22),
            NewProduct(null, "Блендер", categories[2], 4500, 2),
            NewProduct(null, "Коврик для йоги", categories[3], 1800, 31),
            NewProduct(null, "Гантели 5 кг", categories[3], 2200, 12),
            NewProduct(null, "Велосипедный шлем", categories[3], 3400, 4),
            NewProduct(null, "Чистый код", categories[4], 1600, 18),
            NewProduct(null, "Рефакторинг", categories[4], 1900, 9)
        };
        context.Products.AddRange(products);

        var customers = new[]
        {
            NewCustomer("Анна Смирнова", "anna.smirnova@mail.ru", "+7 912 345-67-81", "Москва", 64),
            NewCustomer("Дмитрий Орлов", "d.orlov@yandex.ru", "+7 921 456-78-12", "Санкт-Петербург", 54),
            NewCustomer("Елена Васильева", "elena.vas@gmail.com", "+7 903 567-89-23", "Казань", 49),
            NewCustomer("Игорь Кузнецов", "igor.kuznetsov@mail.ru", "+7 905 678-90-34", "Волгоград", 41),
            NewCustomer("Мария Попова", "m.popova@yandex.ru", "+7 916 789-01-45", "Екатеринбург", 36),
            NewCustomer("Сергей Лебедев", "s.lebedev@gmail.com", "+7 927 890-12-56", "Самара", 28),
            NewCustomer("Ольга Новикова", "olga.novikova@mail.ru", "+7 937 901-23-67", "Москва", 19),
            NewCustomer("Артём Морозов", "artem.morozov@yandex.ru", "+7 962 012-34-78", "Новосибирск", 12),
            NewCustomer("Наталья Егорова", "n.egorova@gmail.com", "+7 985 123-45-89", "Воронеж", 7),
            NewCustomer("Павел Соколов", "pavel.sokolov@mail.ru", "+7 999 234-56-90", "Ростов-на-Дону", 3)
        };
        context.Customers.AddRange(customers);

        context.Users.AddRange(
            new AppUser { Id = Guid.NewGuid(), Login = "admin", PasswordHash = PasswordHasher.Hash("admin123"), FullName = "Алексей Иванов", Role = UserRoles.Admin },
            new AppUser { Id = Guid.NewGuid(), Login = "manager", PasswordHash = PasswordHasher.Hash("manager123"), FullName = "Ирина Петрова", Role = UserRoles.Manager });

        await context.SaveChangesAsync(cancellationToken);

        var random = new Random(2026);
        var today = DateTime.UtcNow.Date;
        var sellable = products.Where(p => p.StockQuantity > 0 || p.Name == "Наушники").ToArray();

        for (var day = 59; day >= 0; day--)
        {
            var ordersInDay = random.Next(0, 4) + (day < 30 ? 1 : 0);
            for (var n = 0; n < ordersInDay; n++)
            {
                var customer = customers[random.Next(customers.Length)];
                if (customer.CreatedAt.Date > today.AddDays(-day))
                {
                    continue;
                }

                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    CustomerId = customer.Id,
                    CreatedAt = today.AddDays(-day).AddHours(9 + random.Next(0, 11)).AddMinutes(random.Next(0, 60)),
                    Status = PickStatus(day, random)
                };

                var linesCount = random.Next(1, 4);
                var picked = sellable.OrderBy(_ => random.Next()).Take(linesCount);
                foreach (var product in picked)
                {
                    var quantity = product.Price > 20000 ? 1 : random.Next(1, 4);
                    order.Items.Add(new OrderItem
                    {
                        Id = Guid.NewGuid(),
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = quantity,
                        Price = product.Price
                    });
                }

                order.TotalPrice = order.Items.Sum(i => i.Price * i.Quantity);
                context.Orders.Add(order);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static string PickStatus(int daysAgo, Random random)
    {
        if (random.Next(0, 12) == 0)
        {
            return OrderStatuses.Cancelled;
        }

        if (daysAgo > 6)
        {
            return OrderStatuses.Delivered;
        }

        if (daysAgo > 3)
        {
            return random.Next(0, 2) == 0 ? OrderStatuses.Shipped : OrderStatuses.Delivered;
        }

        return daysAgo > 1
            ? (random.Next(0, 2) == 0 ? OrderStatuses.Processing : OrderStatuses.Shipped)
            : (random.Next(0, 2) == 0 ? OrderStatuses.New : OrderStatuses.Processing);
    }

    private static Product NewProduct(string? id, string name, Category category, decimal price, int stock)
    {
        return new Product
        {
            Id = id is null ? Guid.NewGuid() : Guid.Parse(id),
            Name = name,
            CategoryId = category.Id,
            Price = price,
            StockQuantity = stock
        };
    }

    private static Customer NewCustomer(string fullName, string email, string phone, string city, int daysAgo)
    {
        return new Customer
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            Phone = phone,
            City = city,
            CreatedAt = DateTime.UtcNow.Date.AddDays(-daysAgo)
        };
    }
}
