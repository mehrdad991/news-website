# News Website

A news publishing website built with ASP.NET Core MVC. Visitors can browse, search and read articles by category, registered users can comment on them, and an admin manages all the content from a dashboard.

I built this as a personal project to practice a complete web application end to end: database design, authentication, authorization, CRUD and server-rendered views.

## Screenshots

The home page, with the sample articles Development seeds into an empty database:

![Home page with the latest articles](docs/screenshots/home.png)

The admin dashboard, with totals for articles, users and comments and the most recent posts:

![Admin dashboard](docs/screenshots/admin-dashboard.png)

## Quick start (Windows)

Clone the repository and double-click **`run.bat`**. That's the whole setup.

The script checks for the .NET SDK, creates your first admin account with a strong random password, and shows that password once so you can save it. Then it starts the site and opens your browser at `http://localhost:5274`. In Development the app creates the LocalDB database from its migrations by itself, so there's no `Update-Database` step and nothing to type into user-secrets. It also fills a completely empty database with a few sample articles and comments, clearly illustrative explainers rather than real reporting, so the home page, search, categories and dashboard have something to show on the first run. Delete or replace them from the admin panel whenever you like. The seeder only ever runs into a completely empty articles table, so it never touches articles of your own, although deleting every last article and restarting in Development will bring the samples back.

Running it again later won't reset anything: the script reuses the admin you already have and never prints a new password. You still need the .NET 8 SDK (or newer) and SQL Server LocalDB, both of which come with Visual Studio, and the script tells you plainly if either one is missing.

The manual steps further down do exactly the same things by hand, if you'd rather see each piece.

## Features

**For readers**

- Home page with the ten most recent articles
- Article list with search across titles and content, combined with a category filter
- Article page with the author, publication date, view count and comments
- Related articles from the same category at the end of each article

**For registered users**

- Registration and login with BCrypt password hashing and cookie authentication
- Commenting on articles, and deleting their own comments

**For the admin**

- A dashboard with totals for articles, users and comments, plus today's articles and the five most recent posts
- Creating, editing and deleting articles, with a category and an optional image URL
- Deleting any comment

The admin area is protected with role-based authorization (`[Authorize(Roles = "Admin")]`), every form that changes data carries an anti-forgery token, and article forms bind only the fields an editor is allowed to set.

## Tech stack

- **C# and ASP.NET Core 8** (MVC, Razor views)
- **Entity Framework Core 8** with migrations
- **SQL Server** (LocalDB by default)
- **BCrypt.Net-Next** for password hashing, ASP.NET Core cookie authentication for sign-in
- **Bootstrap 5**, jQuery and Font Awesome on the front end

The data model has three entities: `User`, `NewsArticle` and `Comment`. Usernames and emails carry unique indexes, comments are removed with their article through a cascade delete, and deleting a user who has written articles is restricted so published content can't lose its author.

## Project structure

```
News/
  Controllers/   Home, News, Account, Admin, Comment
  Data/          ApplicationDbContext, the admin seeder and the sample-content seeder
  Models/        User, NewsArticle, Comment and the login/register view models
  Migrations/    EF Core migration for the initial schema
  Views/         Razor views, grouped by controller
  wwwroot/       Site CSS, JavaScript and the Bootstrap/jQuery libraries
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server — LocalDB is enough, and it comes with Visual Studio
- Git, to clone the repository

## Running it locally

### 1. Clone and restore

The default connection string in `News/appsettings.json` points at LocalDB with a trusted connection, so there's no database password to set. If you use a full SQL Server instance instead, change `Server=` to your instance name.

```bash
git clone <this repository>
cd news-website/News
dotnet restore
```

### 2. Database and migrations

You can skip this step in Development, because the app applies the included migration itself when it starts. Production deliberately doesn't do that, since migrating a live database should be a deployment decision. To create the database by hand anyway, install the EF Core tools if you don't have them yet:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update
```

### 3. Creating the admin account

No admin username or password lives in the code. On startup the app reads an `AdminUser` section from configuration and creates that account once, hashing the password with BCrypt. If the settings are missing it simply starts without an admin. `run.bat` fills them in for you with a random password; the commands below are for doing it yourself.

In development, user-secrets keep the values out of the repository:

```bash
dotnet user-secrets set "AdminUser:Username" "your-username"
dotnet user-secrets set "AdminUser:Email" "you@example.com"
dotnet user-secrets set "AdminUser:Password" "a-long-password"
```

Environment variables work the same way (`AdminUser__Username`, `AdminUser__Email`, `AdminUser__Password`). Changing these values later won't create a second account with the same username or email, and the password isn't updated from configuration, so treat this as first-run setup.

### 4. Start the site

Then start the site:

```bash
dotnet run
```

The development profile serves it at `https://localhost:7158`, with `http://localhost:5274` alongside it. Sign in with the admin you configured and you'll land on the dashboard. In Development, an empty database gets sample articles and comments at startup (`Data/SampleDataSeeder.cs`), attributed to your admin, with cover illustrations kept locally in `wwwroot/images/sample` so nothing depends on the internet. I kept them out of the migration on purpose: the seeder runs only in Development, only when the articles table is completely empty, and it skips itself when no user is configured yet, so Production and existing databases never see it. The comments come from a sample reader account whose password is random bytes that get hashed and thrown away, so nobody can sign in with it.

## Notes and limits

This is a learning project rather than a production newsroom system, and a few things reflect that. Categories are plain text on the article instead of their own table, article images are URLs rather than uploads, and there's no pagination yet, so the article list loads everything that matches the filter. Password reset by email isn't implemented either. Those are the first things I'd add if I took it further.
