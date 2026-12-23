using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;

namespace SRVIndia.Security
{
    /// <summary>
    /// Creates the first SuperAdmin from configuration ("AdminSeed" section) when no admin user exists yet.
    /// </summary>
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

            try
            {
                if (await db.AdminUsers.AnyAsync()) return;

                var username = config["AdminSeed:Username"];
                var password = config["AdminSeed:Password"];
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning("No admin users exist and AdminSeed:Username / AdminSeed:Password are not configured. No one can sign in to the admin panel.");
                    return;
                }

                var user = new AdminUser
                {
                    FullName = config["AdminSeed:FullName"] ?? "Super Admin",
                    Username = username.Trim(),
                    Email = config["AdminSeed:Email"],
                    Role = AdminRoles.SuperAdmin,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                user.PasswordHash = new PasswordHasher<AdminUser>().HashPassword(user, password);

                db.AdminUsers.Add(user);
                await db.SaveChangesAsync();
                logger.LogInformation("Seeded SuperAdmin user '{Username}'. Change its password after first sign-in.", user.Username);
            }
            catch (Exception ex)
            {
                // Most likely the migration has not been applied yet; the site itself should still start.
                logger.LogError(ex, "Admin user seeding failed. Have you run 'dotnet ef database update'?");
            }
        }
    }
}
