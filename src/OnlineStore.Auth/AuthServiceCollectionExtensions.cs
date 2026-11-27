using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Contracts.Auth;

namespace OnlineStore.Auth;

public static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        services.AddSingleton<IAuthService, AuthService>();
        return services;
    }
}
