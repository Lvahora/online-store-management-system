using OnlineStore.Contracts.Customers;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class CustomerEditViewModel : ObservableObject
{
    private readonly ICustomerService _customerService;
    private readonly Guid? _id;
    private string _fullName;
    private string _email;
    private string _phone;
    private string _city;
    private string? _error;

    public CustomerEditViewModel(ICustomerService customerService, CustomerDto? customer)
    {
        _customerService = customerService;
        _id = customer?.Id;
        _fullName = customer?.FullName ?? string.Empty;
        _email = customer?.Email ?? string.Empty;
        _phone = customer?.Phone ?? string.Empty;
        _city = customer?.City ?? string.Empty;
        Title = customer == null ? "Новый клиент" : "Редактирование клиента";
        SaveCommand = new AsyncCommand(SaveAsync);
        CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false));
    }

    public event Action<bool>? CloseRequested;

    public string Title { get; }

    public AsyncCommand SaveCommand { get; }

    public RelayCommand CancelCommand { get; }

    public string FullName
    {
        get => _fullName;
        set => SetField(ref _fullName, value);
    }

    public string Email
    {
        get => _email;
        set => SetField(ref _email, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetField(ref _phone, value);
    }

    public string City
    {
        get => _city;
        set => SetField(ref _city, value);
    }

    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    private async Task SaveAsync(object? parameter)
    {
        var request = new SaveCustomerRequest(_id, FullName, Email, Phone, City);
        var result = await _customerService.SaveCustomerAsync(request);
        if (!result.IsSuccess)
        {
            Error = result.Error;
            return;
        }

        CloseRequested?.Invoke(true);
    }
}
