using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using News.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
    });


var app = builder.Build();

// In Development, create or update the LocalDB database from the included
// migrations, so a fresh clone runs without a manual Update-Database step.
// Production is deliberately left alone: applying migrations there should be
// an explicit deployment decision, not something the app does on its own.
if (app.Environment.IsDevelopment())
{
    try
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        // The site can't do anything useful without its database, so say what
        // most likely went wrong and then let the real error stop startup.
        app.Logger.LogError(ex,
            "Could not create or update the development database. " +
            "Check that SQL Server LocalDB is installed (it comes with Visual Studio) " +
            "and that the DefaultConnection string in appsettings.json points at it.");
        throw;
    }
}

// Creates the first admin from configuration (user-secrets or environment
// variables) when those settings exist. Without them this does nothing.
await AdminSeeder.SeedAsync(app.Services);

// Development only, and only into a completely empty articles table, so a
// fresh clone shows a working site instead of a blank home page.
if (app.Environment.IsDevelopment())
{
    await SampleDataSeeder.SeedAsync(app.Services);
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
