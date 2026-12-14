using Microsoft.Extensions.Logging.Abstractions;
using OnlineStore.Catalog;
using OnlineStore.Contracts.Products;
using Xunit;

namespace OnlineStore.UnitTests.Catalog;

public class ProductServiceTests
{
    private static readonly Guid Smartphone = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Headphones = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly ProductService _service = new(TestDatabase.Create(), NullLogger<ProductService>.Instance);

    [Fact]
    public async Task GetProduct_ExistingProduct_ReturnsProduct()
    {
        var product = await _service.GetProductAsync(Smartphone);
        Assert.NotNull(product);
        Assert.Equal("Смартфон", product!.Name);
    }

    [Fact]
    public async Task GetProduct_NonExistingProduct_ReturnsNull()
    {
        var product = await _service.GetProductAsync(Guid.NewGuid());
        Assert.Null(product);
    }

    [Fact]
    public async Task CheckStock_SufficientStock_ReturnsTrue()
    {
        Assert.True(await _service.CheckStockAsync(Smartphone, 5));
    }

    [Fact]
    public async Task CheckStock_InsufficientStock_ReturnsFalse()
    {
        Assert.False(await _service.CheckStockAsync(Headphones, 1));
    }

    [Fact]
    public async Task CheckStock_ExactQuantity_ReturnsTrue()
    {
        Assert.True(await _service.CheckStockAsync(Smartphone, 10));
    }

    [Fact]
    public async Task GetProducts_SearchByName_ReturnsMatches()
    {
        var products = await _service.GetProductsAsync("смарт", null);
        Assert.Contains(products, p => p.Id == Smartphone);
        Assert.DoesNotContain(products, p => p.Id == Headphones);
    }

    [Fact]
    public async Task SaveProduct_NewProduct_IsSaved()
    {
        var categories = await _service.GetCategoriesAsync();
        var request = new SaveProductRequest(null, "Монитор", categories[0].Id, 18000, 7);

        var result = await _service.SaveProductAsync(request);

        Assert.True(result.IsSuccess);
        var saved = await _service.GetProductAsync(result.Value!.Id);
        Assert.Equal(18000m, saved!.Price);
    }

    [Fact]
    public async Task SaveProduct_NegativePrice_ReturnsError()
    {
        var categories = await _service.GetCategoriesAsync();
        var result = await _service.SaveProductAsync(new SaveProductRequest(null, "Монитор", categories[0].Id, -1, 7));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteProduct_UsedInOrders_ReturnsError()
    {
        var result = await _service.DeleteProductAsync(Smartphone);
        Assert.False(result.IsSuccess);
    }
    [Fact]
    public async Task CheckStock_ZeroQuantity_ReturnsFalse()
    {
        Assert.False(await _service.CheckStockAsync(Smartphone, 0));
    }

    [Fact]
    public async Task CheckStock_NegativeQuantity_ReturnsFalse()
    {
        Assert.False(await _service.CheckStockAsync(Smartphone, -1));
    }

    [Fact]
    public async Task SaveProduct_EmptyName_ReturnsError()
    {
        var categories = await _service.GetCategoriesAsync();
        var result = await _service.SaveProductAsync(new SaveProductRequest(null, "", categories[0].Id, 100, 5));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task SaveProduct_ZeroPrice_ReturnsError()
    {
        var categories = await _service.GetCategoriesAsync();
        var result = await _service.SaveProductAsync(new SaveProductRequest(null, "Тест", categories[0].Id, 0, 5));
        Assert.False(result.IsSuccess);
    }
}
