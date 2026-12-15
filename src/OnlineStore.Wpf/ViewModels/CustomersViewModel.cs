using System.Collections.ObjectModel;
using OnlineStore.Contracts.Customers;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class CustomersViewModel : ObservableObject, IPage
{
    private readonly ICustomerService _customerService;
    private readonly IDialogService _dialogs;
    private string _searchText = string.Empty;
    private CustomerDto? _selected;
    private string? _message;
    private string _countText = string.Empty;

    public CustomersViewModel(ICustomerService customerService, IDialogService dialogs, AppSession session)
    {
        _customerService = customerService;
        _dialogs = dialogs;
        Session = session;
        AddCommand = new AsyncCommand(_ => AddAsync(), _ => session.IsAdmin);
        EditCommand = new AsyncCommand(_ => EditAsync(), _ => session.IsAdmin && Selected != null);
        DeleteCommand = new AsyncCommand(_ => DeleteAsync(), _ => session.IsAdmin && Selected != null);
    }

    public AppSession Session { get; }

    public ObservableCollection<CustomerDto> Items { get; } = new();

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

    public CustomerDto? Selected
    {
        get => _selected;
        set => SetField(ref _selected, value);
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

    public Task LoadAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        var customers = await _customerService.GetCustomersAsync(SearchText);
        Items.Clear();
        foreach (var customer in customers)
        {
            Items.Add(customer);
        }

        CountText = $"Клиентов: {customers.Count}";
    }

    private async Task AddAsync()
    {
        Message = null;
        if (_dialogs.EditCustomer(null))
        {
            await ReloadAsync();
        }
    }

    private async Task EditAsync()
    {
        Message = null;
        if (Selected != null && _dialogs.EditCustomer(Selected))
        {
            await ReloadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (Selected == null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm("Удаление клиента", $"Удалить клиента «{Selected.FullName}»?", "Удалить");
        if (!confirmed)
        {
            return;
        }

        var result = await _customerService.DeleteCustomerAsync(Selected.Id);
        Message = result.IsSuccess ? null : result.Error;
        await ReloadAsync();
    }
}
