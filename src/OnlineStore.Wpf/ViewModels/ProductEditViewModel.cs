using System.Globalization;
using OnlineStore.Contracts.Products;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class ProductEditViewModel : ObservableObject
{
    private readonly IProductService _productService;
    private readonly Guid? _id;
    private string _name;
    private CategoryDto? _category;
    private string _price;
    private string _stock;
    private string? _error;

    public ProductEditViewModel(IProductService productService, ProductDto? product, IReadOnlyList<CategoryDto> categories)
    {
        _productService = productService;
        _id = product?.Id;
        Categories = categories;
        _name = product?.Name ?? string.Empty;
        _category = categories.FirstOrDefault(c => c.Id == product?.CategoryId) ?? categories.FirstOrDefault();
        _price = product == null ? string.Empty : product.Price.ToString("0.##", CultureInfo.CurrentCulture);
        _stock = product == null ? "0" : product.StockQuantity.ToString();
        Title = product == null ? "Новый товар" : "Редактирование товара";
        SaveCommand = new AsyncCommand(SaveAsync);
        CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false));
    }

    public event Action<bool>? CloseRequested;

    public string Title { get; }

    public IReadOnlyList<CategoryDto> Categories { get; }

    public AsyncCommand SaveCommand { get; }

    public RelayCommand CancelCommand { get; }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public CategoryDto? Category
    {
        get => _category;
        set => SetField(ref _category, value);
    }

    public string Price
    {
        get => _price;
        set => SetField(ref _price, value);
    }

    public string Stock
    {
        get => _stock;
        set => SetField(ref _stock, value);
    }

    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    private async Task SaveAsync(object? parameter)
    {
        if (!TryParseDecimal(Price, out var price))
        {
            Error = "Цена указана неверно";
            return;
        }

        if (!int.TryParse(Stock, out var stock))
        {
            Error = "Остаток должен быть целым числом";
            return;
        }

        var request = new SaveProductRequest(_id, Name, Category?.Id ?? Guid.Empty, price, stock);
        var result = await _productService.SaveProductAsync(request);
        if (!result.IsSuccess)
        {
            Error = result.Error;
            return;
        }

        CloseRequested?.Invoke(true);
    }

    private static bool TryParseDecimal(string text, out decimal value)
    {
        var normalized = text.Trim().Replace(',', '.').Replace(" ", string.Empty);
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
