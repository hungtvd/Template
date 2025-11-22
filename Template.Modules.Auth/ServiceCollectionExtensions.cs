using Microsoft.Extensions.DependencyInjection;
using Template.Modules.Auth.Services;

namespace Template.Modules.Auth;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
