using System.Collections.ObjectModel;
using OnlineStore.Contracts.Orders;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class StatusFilter
{
    public StatusFilter(string? key, string title)
    {
        Key = key;
        Title = title;
    }

    public string? Key { get; }
    public string Title { get; }
}

public class OrdersViewModel : ObservableObject, IPage
{
    private readonly IOrderService _orderService;
    private readonly IDialogService _dialogs;
    private string _searchText = string.Empty;
    private StatusFilter _selectedStatus;
    private OrderDto? _selectedOrder;
    private string? _message;
    private string _countText = string.Empty;
    private bool _loading;

    public OrdersViewModel(IOrderService orderService, IDialogService dialogs)
    {
        _orderService = orderService;
        _dialogs = dialogs;

        Statuses.Add(new StatusFilter(null, "Все статусы"));
        foreach (var status in OrderStatuses.All)
        {
            Statuses.Add(new StatusFilter(status, OrderStatuses.Title(status)));
        }

        _selectedStatus = Statuses[0];
        NewOrderCommand = new AsyncCommand(_ => CreateAsync());
        AdvanceCommand = new AsyncCommand(_ => AdvanceAsync(), _ => CanAdvance);
        CancelOrderCommand = new AsyncCommand(_ => CancelAsync(), _ => CanCancel);
    }

    public ObservableCollection<StatusFilter> Statuses { get; } = new();

    public ObservableCollection<OrderDto> Items { get; } = new();

    public AsyncCommand NewOrderCommand { get; }
    public AsyncCommand AdvanceCommand { get; }
    public AsyncCommand CancelOrderCommand { get; }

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

    public StatusFilter SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetField(ref _selectedStatus, value))
            {
                _ = ReloadAsync();
            }
        }
    }

    public OrderDto? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (SetField(ref _selectedOrder, value))
            {
                OnPropertyChanged(nameof(CanAdvance));
                OnPropertyChanged(nameof(CanCancel));
                OnPropertyChanged(nameof(AdvanceTitle));
            }
        }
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

    public bool CanAdvance => SelectedOrder != null && OrderStatuses.Next(SelectedOrder.Status) != null;

    public bool CanCancel => SelectedOrder != null && SelectedOrder.Status is OrderStatuses.New or OrderStatuses.Processing;

    public string AdvanceTitle
    {
        get
        {
            var next = SelectedOrder == null ? null : OrderStatuses.Next(SelectedOrder.Status);
            return next == null ? "Статус изменить нельзя" : $"Перевести в «{OrderStatuses.Title(next)}»";
        }
    }

    public async Task LoadAsync()
    {
        _loading = true;
        SelectedStatus = Statuses[0];
        SearchText = string.Empty;
        _loading = false;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (_loading)
        {
            return;
        }

        var selectedId = SelectedOrder?.Id;
        var orders = await _orderService.GetOrdersAsync(SelectedStatus.Key, SearchText);
        Items.Clear();
        foreach (var order in orders)
        {
            Items.Add(order);
        }

        SelectedOrder = Items.FirstOrDefault(o => o.Id == selectedId) ?? Items.FirstOrDefault();
        CountText = $"Заказов: {orders.Count}";
    }

    private async Task CreateAsync()
    {
        Message = null;
        if (await _dialogs.CreateOrderAsync())
        {
            await ReloadAsync();
        }
    }

    private async Task AdvanceAsync()
    {
        if (SelectedOrder == null)
        {
            return;
        }

        var next = OrderStatuses.Next(SelectedOrder.Status);
        if (next == null)
        {
            return;
        }

        await ChangeAsync(next);
    }

    private async Task CancelAsync()
    {
        if (SelectedOrder == null)
        {
            return;
        }

        var confirmed = _dialogs.Confirm("Отмена заказа", $"Отменить заказ №{SelectedOrder.Number}? Товары вернутся на склад.", "Отменить заказ");
        if (confirmed)
        {
            await ChangeAsync(OrderStatuses.Cancelled);
        }
    }

    private async Task ChangeAsync(string status)
    {
        var result = await _orderService.ChangeStatusAsync(SelectedOrder!.Id, status);
        Message = result.IsSuccess ? null : result.Error;
        await ReloadAsync();
    }
}
