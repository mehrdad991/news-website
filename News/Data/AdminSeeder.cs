using Microsoft.EntityFrameworkCore;
using News.Models;

namespace News.Data
{
    // Creates the first admin account from configuration, so no username,
    // email or password ever has to live in the code or in a migration.
    //
    // Set the values with user-secrets in development:
    //   dotnet user-secrets set "AdminUser:Username" "your-username"
    //   dotnet user-secrets set "AdminUser:Email" "you@example.com"
    //   dotnet user-secrets set "AdminUser:Password" "a-long-password"
    // Environment variables (AdminUser__Username and so on) work too.
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(AdminSeeder));

            try
            {
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var username = config["AdminUser:Username"];
                var email = config["AdminUser:Email"];
                var password = config["AdminUser:Password"];

                // Not configured: the site still runs, it just has no admin yet.
                if (string.IsNullOrWhiteSpace(username) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    return;
                }

                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Already created on an earlier run, so there is nothing to do.
                if (await context.Users.AnyAsync(u => u.Username == username || u.Email == email))
                {
                    return;
                }

                context.Users.Add(new User
                {
                    Username = username.Trim(),
                    Email = email.Trim(),
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    IsAdmin = true,
                    CreatedDate = DateTime.Now
                });

                await context.SaveChangesAsync();
                logger.LogInformation("Admin account created from configuration.");
            }
            catch (Exception ex)
            {
                // A missing database or a bad connection string should not stop
                // the site from starting; the log explains what went wrong.
                logger.LogWarning(ex, "Admin seeding was skipped.");
            }
        }
    }
}
