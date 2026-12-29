using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using web.BgWorkers;
using web.Data;
using web.Data.Seeds;
using web.Infrastructure.Authentication;
using web.Infrastructure.ErrorHandling;
using web.Infrastructure.Files;
using web.Infrastructure.Logging;
using web.Infrastructure.Security;
using web.Managers.CourseMaterials;
using web.Managers.CourseMaterials.Interfaces;
using web.Managers.CourseSlides;
using web.Managers.CourseSlides.Interfaces;
using web.Managers.Courses;
using web.Managers.Courses.Interfaces;
using web.Repositories.CourseImports;
using web.Repositories.CourseImports.Interfaces;
using web.Repositories.Courses;
using web.Repositories.Courses.Interfaces;
using web.Repositories.Logs;
using web.Repositories.Logs.Interfaces;
using web.Repositories.Users;
using web.Repositories.Users.Dtos;
using web.Repositories.Users.Interfaces;

// Baggrundstråde (fx log-sinken) er uafhængige af serverens sprog. Websiderne vises på dansk (UseRequestLocalization nedenfor).
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Serilog og log-database (logging.md). preserveStaticLogger: loggeren hører til denne app og ikke til Serilogs fælles Log.Logger.
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false),
    preserveStaticLogger: true);

// Views i views/ (små bogstaver) og anti-forgery på alle formularer (views.md)
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationFormats.Clear();
    options.ViewLocationFormats.Add("/views/{1}/{0}" + RazorViewEngine.ViewExtension);
    options.ViewLocationFormats.Add("/views/Shared/{0}" + RazorViewEngine.ViewExtension);
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpClient();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<WebDbContext>(options => options.UseSqlite(appDb.ToString()));

// Nøglerne bag login-cookien ligger i app.db, så brugerne stadig er logget ind, når appen flyttes eller bygges igen.
builder.Services.AddDataProtection()
    .SetApplicationName("web")
    .PersistKeysToDbContext<WebDbContext>();

// Authentication (authentication.md)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "web.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.EventsType = typeof(UserCookieEvents);
    });
builder.Services.AddScoped<UserCookieEvents>();

builder.Services.AddAuthorization(options =>
{
    // Alt kræver login, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
        policy.RequireRole(UserClaimTypes.AdminRole));

    options.AddPolicy(AuthorizationPolicies.RootOnly, policy =>
        policy.RequireRole(UserClaimTypes.RootRole));
});

// Repositories
builder.Services.AddSingleton<AppFileStore>();
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseImportRepository, CourseImportRepository>();

// Managers
builder.Services.AddScoped<ICourseManager, CourseManager>();
builder.Services.AddScoped<ICourseMaterialManager, CourseMaterialManager>();
builder.Services.AddScoped<ICourseSlideManager, CourseSlideManager>();

// Eksterne services

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<CourseImportCleanupWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<WebDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);

    // Root-brugeren følger Users:Root ved hver opstart
    var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    var rootResult = await userRepository.EnsureRootAsync(app.Configuration["Users:Root:UserName"], app.Configuration["Users:Root:Password"]);
    switch (rootResult)
    {
        case EnsureRootResult.Disabled:
            app.Logger.LogWarning("Root er slået fra, fordi Users:Root:Password er tom.");
            break;
        case EnsureRootResult.UserNameMissing:
            throw new InvalidOperationException("Appen kan ikke starte: Users:Root:UserName er tom.");
        case EnsureRootResult.PasswordTooShort:
            throw new InvalidOperationException($"Appen kan ikke starte: Users:Root:Password skal være mindst {UserRepository.MinRootPasswordLength} tegn.");
        case EnsureRootResult.UserNameTaken:
            throw new InvalidOperationException("Appen kan ikke starte: brugernavnet i Users:Root:UserName tilhører en anden bruger. Vælg et andet navn.");
    }

    // Kurser fra en ældre version af Academy bringes til det nuværende kursusformat
    await scope.ServiceProvider.GetRequiredService<ICourseManager>().UpgradeAllAsync();
}

// Websider får fejlsiden. GlobalExceptionHandler logger, så middlewaren skal ikke logge en gang til.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Home/Error",
    SuppressDiagnosticsCallback = _ => true
});

// Content-Security-Policy m.m. på alle svar, også fejlsiden
app.UseMiddleware<SecurityHeadersMiddleware>();

// Tomme 4xx/5xx-svar viser statussiden
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();
app.UseRequestLocalization("da-DK");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Statiske filer fra wwwroot/ (anonymt, så login-siden har sit css) og standard-routen
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
