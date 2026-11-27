using OnlineStore.Contracts.Customers;
using OnlineStore.Contracts.Products;

namespace OnlineStore.Wpf.Infrastructure;

public interface IDialogService
{
    bool Confirm(string title, string text, string confirmText);
    bool EditProduct(ProductDto? product, IReadOnlyList<CategoryDto> categories);
    bool EditCustomer(CustomerDto? customer);
    Task<bool> CreateOrderAsync();
}
