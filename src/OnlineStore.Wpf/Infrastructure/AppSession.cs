using OnlineStore.Contracts.Auth;

namespace OnlineStore.Wpf.Infrastructure;

public class AppSession
{
    public UserDto? User { get; set; }

    public bool IsAdmin => User?.Role == UserRoles.Admin;

    public string RoleTitle => IsAdmin ? "Администратор" : "Менеджер";
}
