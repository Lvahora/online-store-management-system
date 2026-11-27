using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly ProductsViewModel _products;
    private readonly OrdersViewModel _orders;
    private readonly CustomersViewModel _customers;
    private IPage? _current;

    public MainViewModel(
        AppSession session,
        DashboardViewModel dashboard,
        ProductsViewModel products,
        OrdersViewModel orders,
        CustomersViewModel customers,
        string databaseInfo)
    {
        Session = session;
        DatabaseInfo = databaseInfo;
        _dashboard = dashboard;
        _products = products;
        _orders = orders;
        _customers = customers;
        NavigateCommand = new RelayCommand(Navigate);
        LogoutCommand = new RelayCommand(_ => LogoutRequested?.Invoke());
        Navigate("dashboard");
    }

    public event Action? LogoutRequested;

    public AppSession Session { get; }

    public string DatabaseInfo { get; }

    public IPage? Current
    {
        get => _current;
        private set => SetField(ref _current, value);
    }

    public RelayCommand NavigateCommand { get; }

    public RelayCommand LogoutCommand { get; }

    private async void Navigate(object? parameter)
    {
        Current = (parameter as string) switch
        {
            "products" => _products,
            "orders" => _orders,
            "customers" => _customers,
            _ => _dashboard
        };
        await Current.LoadAsync();
    }
}
