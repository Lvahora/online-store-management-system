using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using OnlineStore.Auth;
using OnlineStore.Catalog;
using OnlineStore.Contracts.Auth;
using OnlineStore.Data;
using OnlineStore.Orders;
using OnlineStore.Wpf.Infrastructure;
using OnlineStore.Wpf.ViewModels;
using OnlineStore.Wpf.Views;

namespace OnlineStore.Wpf;

public partial class App : Application
{
    private ServiceProvider? _services;
    private string _databaseInfo = string.Empty;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AsyncCommand.ErrorHandler = ex => ShowFatal($"Ошибка операции: {ex.GetBaseException().Message}");
        DispatcherUnhandledException += (s, args) =>
        {
            args.Handled = true;
            ShowFatal($"Непредвиденная ошибка: {args.Exception.GetBaseException().Message}");
        };
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            ShowFatal("В appsettings.json не задана строка подключения Default");
            return;
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        _databaseInfo = $"{builder.Host}:{builder.Port} · {builder.Database}";

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddDebug());
        services.AddStoreDatabase(connectionString);
        services.AddCatalogModule();
        services.AddOrdersModule();
        services.AddAuthModule();
        services.AddSingleton<AppSession>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<ProductsViewModel>();
        services.AddSingleton<OrdersViewModel>();
        services.AddSingleton<CustomersViewModel>();
        _services = services.BuildServiceProvider();

        try
        {
            var factory = _services.GetRequiredService<IDbContextFactory<StoreDbContext>>();
            await DatabaseInitializer.InitializeAsync(factory);
        }
        catch (Exception ex)
        {
            ShowFatal($"Не удалось подключиться к PostgreSQL ({_databaseInfo}). {ex.GetBaseException().Message}");
            return;
        }

        ShowLogin();
    }

    private void ShowLogin()
    {
        var viewModel = new LoginViewModel(_services!.GetRequiredService<IAuthService>(), _databaseInfo);
        var window = new LoginWindow { DataContext = viewModel };
        viewModel.LoggedIn += user =>
        {
            _services!.GetRequiredService<AppSession>().User = user;
            ShowMain();
            window.Close();
        };
        MainWindow = window;
        window.Show();
    }

    private void ShowMain()
    {
        var provider = _services!;
        var viewModel = new MainViewModel(
            provider.GetRequiredService<AppSession>(),
            provider.GetRequiredService<DashboardViewModel>(),
            provider.GetRequiredService<ProductsViewModel>(),
            provider.GetRequiredService<OrdersViewModel>(),
            provider.GetRequiredService<CustomersViewModel>(),
            _databaseInfo);

        var window = new MainWindow { DataContext = viewModel };
        viewModel.LogoutRequested += () =>
        {
            provider.GetRequiredService<AppSession>().User = null;
            ShowLogin();
            window.Close();
        };
        MainWindow = window;
        window.Closed += (_, _) =>
        {
            if (MainWindow == window)
            {
                Shutdown();
            }
        };
        window.Show();
    }

    private void ShowFatal(string text)
    {
        var window = new ConfirmWindow("Ошибка запуска", text, "Закрыть", false);
        window.ShowDialog();
        Shutdown(1);
    }
}
