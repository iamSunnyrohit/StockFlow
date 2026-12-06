using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StockFlow.Application.Common;

namespace StockFlow.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        string? adminEmail,
        string? adminPassword,
        string? adminFullName,
        ILogger logger)
    {
        var roleManager = services
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = role });

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create role '{role}': " +
                    string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();

        if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail)
            || string.IsNullOrEmpty(adminPassword))
        {
            logger.LogWarning(
                "No Admin user exists and Seed:AdminEmail / Seed:AdminPassword " +
                "are not configured. Nobody will be able to log in as Admin.");
            return;
        }

        if (await users.FindByEmailAsync(adminEmail.Trim()) is not null)
        {
            logger.LogWarning(
                "A user with the configured admin email already exists " +
                "but is not an Admin. Skipping admin seeding.");
            return;
        }

        var admin = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = adminEmail.Trim(),
            Email = adminEmail.Trim(),
            EmailConfirmed = true,
            FullName = string.IsNullOrWhiteSpace(adminFullName)
                ? "Administrator"
                : adminFullName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var created = await users.CreateAsync(admin, adminPassword);

        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not seed the admin user: " +
                string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(admin, Roles.Admin);

        logger.LogInformation("Seeded the initial Admin user {Email}.", admin.Email);
    }
}
