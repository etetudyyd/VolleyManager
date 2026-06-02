using Auth.Contracts;
using Auth.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;

namespace VolleyManager.Api.Development;

public static class DevelopmentAdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        string? email = configuration["Auth:DevelopmentAdmin:Email"];
        string? password = configuration["Auth:DevelopmentAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        UserManager<ApplicationUser> userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        RoleManager<IdentityRole<Guid>> roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        await AuthRoleSeeder.SeedAsync(roleManager);

        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            user = new ApplicationUser
            {
                Id = Guid.CreateVersion7(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "WVL",
                CreatedAt = now,
                UpdatedAt = now,
            };

            IdentityResult createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                ThrowSeedError("create development admin", createResult);
            }
        }
        else
        {
            user.EmailConfirmed = true;
            user.FirstName = string.IsNullOrWhiteSpace(user.FirstName) ? "Admin" : user.FirstName;
            user.LastName = string.IsNullOrWhiteSpace(user.LastName) ? "WVL" : user.LastName;
            user.UpdatedAt = DateTimeOffset.UtcNow;

            IdentityResult updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                ThrowSeedError("update development admin", updateResult);
            }

            if (await userManager.HasPasswordAsync(user))
            {
                IdentityResult removePasswordResult = await userManager.RemovePasswordAsync(user);
                if (!removePasswordResult.Succeeded)
                {
                    ThrowSeedError("remove development admin password", removePasswordResult);
                }
            }

            IdentityResult passwordResult = await userManager.AddPasswordAsync(user, password);
            if (!passwordResult.Succeeded)
            {
                ThrowSeedError("set development admin password", passwordResult);
            }
        }

        if (!await userManager.IsInRoleAsync(user, AuthRoleNames.ADMIN))
        {
            IdentityResult roleResult = await userManager.AddToRoleAsync(user, AuthRoleNames.ADMIN);
            if (!roleResult.Succeeded)
            {
                ThrowSeedError("assign development admin role", roleResult);
            }
        }
    }

    private static void ThrowSeedError(string action, IdentityResult result)
    {
        string errors = string.Join(", ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Failed to {action}: {errors}");
    }
}
