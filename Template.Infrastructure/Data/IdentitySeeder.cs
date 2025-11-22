using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Template.Infrastructure.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<IdentityUser>>();

        // Roles to create
        string[] roles = new[] { "SystemAdmin", "Admin", "User" };
        foreach (var r in roles)
        {
            if (!await roleManager.RoleExistsAsync(r))
            {
                var rr = new IdentityRole(r);
                await roleManager.CreateAsync(rr);
            }
        }

        // Default admin from configuration
        var adminSection = configuration.GetSection("DefaultAdmin");
        var adminUser = adminSection.GetValue<string>("UserName") ?? "systemadmin";
        var adminEmail = adminSection.GetValue<string>("Email") ?? "systemadmin@example.com";
        var adminPass = adminSection.GetValue<string>("Password") ?? "Admin@12345";

        var existing = await userManager.FindByNameAsync(adminUser);
        if (existing == null)
        {
            var user = new IdentityUser { UserName = adminUser, Email = adminEmail };
            var res = await userManager.CreateAsync(user, adminPass);
            if (res.Succeeded)
            {
                await userManager.AddToRoleAsync(user, "SystemAdmin");
            }
        }
    }
}
