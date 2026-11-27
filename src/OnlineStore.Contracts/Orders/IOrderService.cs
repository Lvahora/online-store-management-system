using OnlineStore.Contracts.Common;

namespace OnlineStore.Contracts.Orders;

public interface IOrderService
{
    Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDto>> GetOrdersAsync(string? status, string? search, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> ChangeStatusAsync(Guid orderId, string status, CancellationToken cancellationToken = default);
}
