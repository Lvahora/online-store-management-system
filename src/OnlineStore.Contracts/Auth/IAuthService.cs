using OnlineStore.Contracts.Common;

namespace OnlineStore.Contracts.Auth;

public interface IAuthService
{
    Task<ServiceResult<UserDto>> LoginAsync(string login, string password, CancellationToken cancellationToken = default);
}
