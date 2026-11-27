using OnlineStore.Contracts.Common;

namespace OnlineStore.Contracts.Products;

public interface IProductService
{
    Task<ProductDto?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<bool> CheckStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, Guid? categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> SaveProductAsync(SaveProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteProductAsync(Guid productId, CancellationToken cancellationToken = default);
}
