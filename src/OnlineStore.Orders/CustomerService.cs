using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineStore.Contracts.Common;
using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Orders;
using OnlineStore.Data;
using OnlineStore.Data.Entities;

namespace OnlineStore.Orders;

public class CustomerService : ICustomerService
{
    private readonly IDbContextFactory<StoreDbContext> _factory;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IDbContextFactory<StoreDbContext> factory, ILogger<CustomerService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var query = context.Customers.Include(c => c.Orders).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            query = query.Where(c => c.FullName.ToLower().Contains(text) || c.Email.ToLower().Contains(text) || c.City.ToLower().Contains(text));
        }

        var customers = await query.OrderBy(c => c.FullName).ToListAsync(cancellationToken);
        return customers.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<CustomerDto>> SaveCustomerAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 200)
        {
            return ServiceResult<CustomerDto>.Fail("Имя обязательно (до 200 символов)");
        }

        var email = request.Email?.Trim() ?? string.Empty;
        if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") || email.Length > 200)
        {
            return ServiceResult<CustomerDto>.Fail("Укажите корректный email");
        }

        if ((request.Phone?.Length ?? 0) > 40 || (request.City?.Length ?? 0) > 100)
        {
            return ServiceResult<CustomerDto>.Fail("Телефон до 40 символов, город до 100 символов");
        }

        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var duplicate = await context.Customers.AnyAsync(c => c.Email == email && c.Id != request.Id, cancellationToken);
        if (duplicate)
        {
            return ServiceResult<CustomerDto>.Fail("Клиент с таким email уже есть");
        }

        Customer? customer;
        if (request.Id.HasValue)
        {
            customer = await context.Customers.Include(c => c.Orders).FirstOrDefaultAsync(c => c.Id == request.Id.Value, cancellationToken);
            if (customer == null)
            {
                return ServiceResult<CustomerDto>.Fail("Клиент не найден");
            }
        }
        else
        {
            customer = new Customer { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
            context.Customers.Add(customer);
        }

        customer.FullName = request.FullName.Trim();
        customer.Email = email;
        customer.Phone = request.Phone.Trim();
        customer.City = request.City.Trim();

        await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Клиент {CustomerId} сохранён", customer.Id);
        return ServiceResult<CustomerDto>.Ok(ToDto(customer));
    }

    public async Task<ServiceResult<bool>> DeleteCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
        if (customer == null)
        {
            return ServiceResult<bool>.Fail("Клиент не найден");
        }

        var hasOrders = await context.Orders.AnyAsync(o => o.CustomerId == customerId, cancellationToken);
        if (hasOrders)
        {
            return ServiceResult<bool>.Fail("У клиента есть заказы, удалить его нельзя");
        }

        context.Customers.Remove(customer);
        await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Клиент {CustomerId} удалён", customerId);
        return ServiceResult<bool>.Ok(true);
    }

    private static CustomerDto ToDto(Customer customer)
    {
        var paid = customer.Orders.Where(o => o.Status != OrderStatuses.Cancelled).ToList();
        return new CustomerDto(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.City, paid.Count, paid.Sum(o => o.TotalPrice));
    }
}
