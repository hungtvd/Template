using Microsoft.Extensions.DependencyInjection;
using Template.Modules.Users.Services;

namespace Template.Modules.Users;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();

        return services;
    }
}
