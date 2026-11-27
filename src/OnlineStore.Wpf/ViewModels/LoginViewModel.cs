using System.Windows.Controls;
using OnlineStore.Contracts.Auth;
using OnlineStore.Wpf.Infrastructure;

namespace OnlineStore.Wpf.ViewModels;

public class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private string _login = string.Empty;
    private string? _error;

    public LoginViewModel(IAuthService authService, string databaseInfo)
    {
        _authService = authService;
        DatabaseInfo = databaseInfo;
        LoginCommand = new AsyncCommand(SignInAsync);
    }

    public event Action<UserDto>? LoggedIn;

    public string DatabaseInfo { get; }

    public string Login
    {
        get => _login;
        set => SetField(ref _login, value);
    }

    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    public AsyncCommand LoginCommand { get; }

    private async Task SignInAsync(object? parameter)
    {
        var password = (parameter as PasswordBox)?.Password ?? string.Empty;
        var result = await _authService.LoginAsync(Login, password);
        if (!result.IsSuccess)
        {
            Error = result.Error;
            return;
        }

        Error = null;
        LoggedIn?.Invoke(result.Value!);
    }
}
