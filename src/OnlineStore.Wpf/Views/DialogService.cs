using System.Windows;
using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Orders;
using OnlineStore.Contracts.Products;
using OnlineStore.Wpf.Infrastructure;
using OnlineStore.Wpf.ViewModels;

namespace OnlineStore.Wpf.Views;

public class DialogService : IDialogService
{
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;

    public DialogService(IProductService productService, ICustomerService customerService, IOrderService orderService)
    {
        _productService = productService;
        _customerService = customerService;
        _orderService = orderService;
    }

    public bool Confirm(string title, string text, string confirmText)
    {
        var window = new ConfirmWindow(title, text, confirmText, true);
        return Show(window);
    }

    public bool EditProduct(ProductDto? product, IReadOnlyList<CategoryDto> categories)
    {
        var viewModel = new ProductEditViewModel(_productService, product, categories);
        var window = new ProductEditWindow { DataContext = viewModel };
        viewModel.CloseRequested += result => window.DialogResult = result;
        return Show(window);
    }

    public bool EditCustomer(CustomerDto? customer)
    {
        var viewModel = new CustomerEditViewModel(_customerService, customer);
        var window = new CustomerEditWindow { DataContext = viewModel };
        viewModel.CloseRequested += result => window.DialogResult = result;
        return Show(window);
    }

    public async Task<bool> CreateOrderAsync()
    {
        var customers = await _customerService.GetCustomersAsync(null);
        var products = await _productService.GetProductsAsync(null, null);
        var viewModel = new OrderCreateViewModel(_orderService, customers, products);
        var window = new OrderCreateWindow { DataContext = viewModel };
        viewModel.CloseRequested += result => window.DialogResult = result;
        return Show(window);
    }

    private static bool Show(Window window)
    {
        window.Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow;
        return window.ShowDialog() == true;
    }
}
