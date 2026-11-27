using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineStore.Contracts.Auth;
using OnlineStore.Contracts.Common;
using OnlineStore.Data;

namespace OnlineStore.Auth;

public class AuthService : IAuthService
{
    private readonly IDbContextFactory<StoreDbContext> _factory;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IDbContextFactory<StoreDbContext> factory, ILogger<AuthService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<ServiceResult<UserDto>> LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            return ServiceResult<UserDto>.Fail("Введите логин и пароль");
        }

        await using var context = await _factory.CreateDbContextAsync(cancellationToken);
        var user = await context.Users.FirstOrDefaultAsync(u => u.Login == login.Trim(), cancellationToken);

        if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            _logger.LogWarning("Неудачная попытка входа для логина {Login}", login);
            return ServiceResult<UserDto>.Fail("Неверный логин или пароль");
        }

        _logger.LogInformation("Пользователь {Login} вошёл в систему", user.Login);
        return ServiceResult<UserDto>.Ok(new UserDto(user.Id, user.Login, user.FullName, user.Role));
    }
}
