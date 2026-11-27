using OnlineStore.Contracts.Common;

namespace OnlineStore.Contracts.Customers;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> SaveCustomerAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);
}
