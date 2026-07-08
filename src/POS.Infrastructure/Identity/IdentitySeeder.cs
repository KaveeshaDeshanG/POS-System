using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace POS.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var logger = services.GetRequiredService<ILogger<AppUser>>();

        // Seed roles
        string[] roles = ["Admin", "Cashier"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Seeded role: {Role}", role);
            }
        }

        // Seed admin
        const string adminEmail = "admin@shoppos.com";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new AppUser
            {
                FullName = "System Admin",
                Email = adminEmail,
                UserName = adminEmail,
                EmailConfirmed = true,
                IsActive = true
            };
            var result = await userManager.CreateAsync(admin, "Admin@123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
                logger.LogInformation("Seeded admin user: {Email}", adminEmail);
            }
            else
            {
                logger.LogWarning("Failed to seed admin: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Seed demo cashier
        const string cashierEmail = "cashier@shoppos.com";
        if (await userManager.FindByEmailAsync(cashierEmail) is null)
        {
            var cashier = new AppUser
            {
                FullName = "Demo Cashier",
                Email = cashierEmail,
                UserName = cashierEmail,
                EmailConfirmed = true,
                IsActive = true
            };
            var result = await userManager.CreateAsync(cashier, "Cashier@123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(cashier, "Cashier");
                logger.LogInformation("Seeded cashier user: {Email}", cashierEmail);
            }
        }
    }
}
