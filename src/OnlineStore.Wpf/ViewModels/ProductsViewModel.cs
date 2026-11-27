using System.Collections.ObjectModel;
using OnlineStore.Contracts.Products;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class ProductsViewModel : ObservableObject, IPage
{
    private readonly IProductService _productService;
    private readonly IDialogService _dialogs;
    private string _searchText = string.Empty;
    private CategoryDto? _selectedCategory;
    private ProductDto? _selectedProduct;
    private string? _message;
    private string _countText = string.Empty;
    private bool _loading;

    public ProductsViewModel(IProductService productService, IDialogService dialogs, AppSession session)
    {
        _productService = productService;
        _dialogs = dialogs;
        Session = session;
        AddCommand = new AsyncCommand(_ => AddAsync(), _ => session.IsAdmin);
        EditCommand = new AsyncCommand(_ => EditAsync(), _ => session.IsAdmin && SelectedProduct != null);
        DeleteCommand = new AsyncCommand(_ => DeleteAsync(), _ => session.IsAdmin && SelectedProduct != null);
    }

    public AppSession Session { get; }

    public ObservableCollection<ProductDto> Items { get; } = new();

    public ObservableCollection<CategoryDto> Categories { get; } = new();

    public AsyncCommand AddCommand { get; }
    public AsyncCommand EditCommand { get; }
    public AsyncCommand DeleteCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetField(ref _searchText, value))
            {
                _ = ReloadAsync();
            }
        }
    }

    public CategoryDto? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetField(ref _selectedCategory, value))
            {
                _ = ReloadAsync();
            }
        }
    }

    public ProductDto? SelectedProduct
    {
        get => _selectedProduct;
        set => SetField(ref _selectedProduct, value);
    }

    public string? Message
    {
        get => _message;
        private set => SetField(ref _message, value);
    }

    public string CountText
    {
        get => _countText;
        private set => SetField(ref _countText, value);
    }

    public async Task LoadAsync()
    {
        _loading = true;
        var categories = await _productService.GetCategoriesAsync();
        Categories.Clear();
        Categories.Add(new CategoryDto(Guid.Empty, "Все категории"));
        foreach (var category in categories)
        {
            Categories.Add(category);
        }

        SelectedCategory = Categories[0];
        _loading = false;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (_loading)
        {
            return;
        }

        var categoryId = SelectedCategory == null || SelectedCategory.Id == Guid.Empty ? (Guid?)null : SelectedCategory.Id;
        var products = await _productService.GetProductsAsync(SearchText, categoryId);
        Items.Clear();
        foreach (var product in products)
        {
            Items.Add(product);
        }

        CountText = $"Товаров: {products.Count}";
    }

    private async Task AddAsync()
    {
        Message = null;
        var categories = await _productService.GetCategoriesAsync();
        if (_dialogs.EditProduct(null, categories))
        {
            await ReloadAsync();
        }
    }

    private async Task EditAsync()
    {
        Message = null;
        var categories = await _productService.GetCategoriesAsync();
        if (SelectedProduct != null && _dialogs.EditProduct(SelectedProduct, categories))
        {
            await ReloadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedProduct == null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm("Удаление товара", $"Удалить товар «{SelectedProduct.Name}»? Это действие нельзя отменить.", "Удалить");
        if (!confirmed)
        {
            return;
        }

        var result = await _productService.DeleteProductAsync(SelectedProduct.Id);
        Message = result.IsSuccess ? null : result.Error;
        await ReloadAsync();
    }
}
