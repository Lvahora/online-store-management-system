using System.Collections.ObjectModel;
using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Products;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class OrderLine
{
    public OrderLine(ProductDto product, int quantity)
    {
        ProductId = product.Id;
        Name = product.Name;
        Price = product.Price;
        Quantity = quantity;
    }

    public Guid ProductId { get; }
    public string Name { get; }
    public decimal Price { get; }
    public int Quantity { get; }
    public decimal Sum => Price * Quantity;
}

public class OrderCreateViewModel : ObservableObject
{
    private readonly IOrderService _orderService;
    private CustomerDto? _customer;
    private ProductDto? _product;
    private string _quantity = "1";
    private OrderLine? _selectedLine;
    private string? _error;

    public OrderCreateViewModel(
        IOrderService orderService,
        IReadOnlyList<CustomerDto> customers,
        IReadOnlyList<ProductDto> products)
    {
        _orderService = orderService;
        Customers = customers;
        Products = products.Where(p => p.StockQuantity > 0).ToList();
        AddLineCommand = new RelayCommand(_ => AddLine());
        RemoveLineCommand = new RelayCommand(_ => RemoveLine(), _ => SelectedLine != null);
        IncreaseCommand = new RelayCommand(_ => ChangeQuantity(SelectedLine, 1), _ => SelectedLine != null);
        DecreaseCommand = new RelayCommand(_ => ChangeQuantity(SelectedLine, -1), _ => SelectedLine != null);
        CreateCommand = new AsyncCommand(CreateAsync);
        CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false));
    }

    public event Action<bool>? CloseRequested;

    public IReadOnlyList<CustomerDto> Customers { get; }
    public IReadOnlyList<ProductDto> Products { get; }
    public ObservableCollection<OrderLine> Lines { get; } = new();

    public RelayCommand AddLineCommand { get; }
    public RelayCommand RemoveLineCommand { get; }
    public RelayCommand IncreaseCommand { get; }
    public RelayCommand DecreaseCommand { get; }
    public AsyncCommand CreateCommand { get; }
    public RelayCommand CancelCommand { get; }

    public CustomerDto? Customer
    {
        get => _customer;
        set => SetField(ref _customer, value);
    }

    public ProductDto? Product
    {
        get => _product;
        set => SetField(ref _product, value);
    }

    public string Quantity
    {
        get => _quantity;
        set => SetField(ref _quantity, value);
    }

    public OrderLine? SelectedLine
    {
        get => _selectedLine;
        set => SetField(ref _selectedLine, value);
    }

    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    public string Total => Format.Money(Lines.Sum(l => l.Sum));

    private void AddLine()
    {
        if (Product == null)
        {
            Error = "Выберите товар";
            return;
        }

        if (!int.TryParse(Quantity, out var quantity) || quantity <= 0)
        {
            Error = "Количество должно быть больше нуля";
            return;
        }

        var existing = Lines.FirstOrDefault(l => l.ProductId == Product.Id);
        var total = quantity + (existing?.Quantity ?? 0);
        if (total > Product.StockQuantity)
        {
            Error = $"Недостаточно товара «{Product.Name}», доступно {Product.StockQuantity}";
            return;
        }

        if (existing != null)
        {
            Lines.Remove(existing);
        }

        Lines.Add(new OrderLine(Product, total));
        Error = null;
        Quantity = "1";
        OnPropertyChanged(nameof(Total));
    }

    private void RemoveLine()
    {
        if (SelectedLine != null)
        {
            Lines.Remove(SelectedLine);
            OnPropertyChanged(nameof(Total));
        }
    }

    public void ChangeQuantity(OrderLine line, int delta)
    {
        if (line == null) return;
        var newQty = line.Quantity + delta;
        if (newQty <= 0)
        {
            Lines.Remove(line);
            OnPropertyChanged(nameof(Total));
            return;
        }
        var product = Products.FirstOrDefault(p => p.Id == line.ProductId);
        if (product != null && newQty > product.StockQuantity)
        {
            Error = $"Недостаточно товара «{product.Name}», доступно {product.StockQuantity}";
            return;
        }
        Lines.Remove(line);
        Lines.Add(new OrderLine(product!, newQty));
        Error = null;
        OnPropertyChanged(nameof(Total));
    }

    private async Task CreateAsync(object? parameter)
    {
        var request = new CreateOrderRequest(
            Customer?.Id ?? Guid.Empty,
            Lines.Select(l => new OrderItemRequest(l.ProductId, l.Quantity)).ToList());

        var result = await _orderService.CreateOrderAsync(request);
        if (!result.IsSuccess)
        {
            Error = result.Error;
            return;
        }

        CloseRequested?.Invoke(true);
    }
}
