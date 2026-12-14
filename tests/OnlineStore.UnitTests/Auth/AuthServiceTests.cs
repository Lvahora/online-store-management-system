using Microsoft.Extensions.Logging.Abstractions;
using OnlineStore.Auth;
using OnlineStore.Contracts.Auth;
using Xunit;

namespace OnlineStore.UnitTests.Auth;

public class AuthServiceTests
{
    private readonly AuthService _service = new(TestDatabase.Create(), NullLogger<AuthService>.Instance);

    [Fact]
    public async Task Login_CorrectPassword_ReturnsUser()
    {
        var result = await _service.LoginAsync("admin", "admin123");

        Assert.True(result.IsSuccess);
        Assert.Equal(UserRoles.Admin, result.Value!.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsError()
    {
        var result = await _service.LoginAsync("admin", "wrong");
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Login_EmptyLogin_ReturnsError()
    {
        var result = await _service.LoginAsync("", "admin123");
        Assert.False(result.IsSuccess);
    }
    [Fact]
    public async Task Login_EmptyPassword_ReturnsError()
    {
        var result = await _service.LoginAsync("admin", "");
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Login_Manager_CorrectPassword_ReturnsUser()
    {
        var result = await _service.LoginAsync("manager", "manager123");
        Assert.True(result.IsSuccess);
        Assert.Equal(UserRoles.Manager, result.Value!.Role);
    }
}
