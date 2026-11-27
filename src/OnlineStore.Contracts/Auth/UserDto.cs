namespace OnlineStore.Contracts.Auth;

public record UserDto(
    Guid Id,
    string Login,
    string FullName,
    string Role
);

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
}
