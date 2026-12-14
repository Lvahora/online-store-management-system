using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineStore.Contracts.Common;
using OnlineStore.Contracts.Products;
using OnlineStore.Data;
using OnlineStore.Data.Entities;

namespace OnlineStore.Catalog;

public class ProductService : IProductService
{
    private readonly IDbContextFactory<StoreDbContext> _factory;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IDbContextFactory<StoreDbContext> factory, ILogger<ProductService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<ProductDto?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Запрос товара {ProductId}", productId);
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var product = await context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product == null)
        {
            _logger.LogWarning("Товар {ProductId} не найден", productId);
            return null;
        }

        return ToDto(product);
    }

    public async Task<bool> CheckStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Проверка остатка товара {ProductId}, количество {Quantity}", productId, quantity);
        if (quantity <= 0) return false;
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var stock = await context.Products
            .Where(p => p.Id == productId)
            .Select(p => (int?)p.StockQuantity)
            .FirstOrDefaultAsync(cancellationToken);

        if (stock == null)
        {
            _logger.LogWarning("Товар {ProductId} не найден при проверке остатка", productId);
            return false;
        }

        var hasStock = stock.Value >= quantity;
        _logger.LogInformation("Товар {ProductId}: остаток {Stock}, запрошено {Quantity}, результат {HasStock}",
            productId, stock.Value, quantity, hasStock);
        return hasStock;
    }

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, Guid? categoryId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var query = context.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(text));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        var products = await query.OrderBy(p => p.Name).ToListAsync(cancellationToken);
        return products.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var categories = await context.Categories.OrderBy(c => c.Name).ToListAsync(cancellationToken);
        return categories.Select(c => new CategoryDto(c.Id, c.Name)).ToList();
    }

    public async Task<ServiceResult<ProductDto>> SaveProductAsync(SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<ProductDto>.Fail("Укажите название товара");
        }

        if (request.Price <= 0)
        {
            return ServiceResult<ProductDto>.Fail("Цена должна быть больше нуля");
        }

        if (request.StockQuantity < 0)
        {
            return ServiceResult<ProductDto>.Fail("Остаток не может быть отрицательным");
        }

        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category == null)
        {
            return ServiceResult<ProductDto>.Fail("Выберите категорию");
        }

        Product? product;
        if (request.Id.HasValue)
        {
            product = await context.Products.FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken);
            if (product == null)
            {
                return ServiceResult<ProductDto>.Fail("Товар не найден");
            }
        }
        else
        {
            product = new Product { Id = Guid.NewGuid() };
            context.Products.Add(product);
        }

        product.Name = request.Name.Trim();
        product.CategoryId = category.Id;
        product.Category = category;
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;

        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return ServiceResult<ProductDto>.Fail("Товар уже изменён другим пользователем. Обновите данные и повторите"); }
        catch (DbUpdateException) { return ServiceResult<ProductDto>.Fail("Не удалось сохранить товар: проверьте данные"); }
        _logger.LogInformation("Товар {ProductId} сохранён", product.Id);
        return ServiceResult<ProductDto>.Ok(ToDto(product));
    }

    public async Task<ServiceResult<bool>> DeleteProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var product = await context.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product == null)
        {
            return ServiceResult<bool>.Fail("Товар не найден");
        }

        var inOrders = await context.OrderItems.AnyAsync(i => i.ProductId == productId, cancellationToken);
        if (inOrders)
        {
            return ServiceResult<bool>.Fail("Товар есть в заказах, удалить его нельзя");
        }

        context.Products.Remove(product);
        await context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Товар {ProductId} удалён", productId);
        return ServiceResult<bool>.Ok(true);
    }

    private static ProductDto ToDto(Product product)
    {
        return new ProductDto(product.Id, product.Name, product.CategoryId, product.Category.Name, product.Price, product.StockQuantity);
    }
}
