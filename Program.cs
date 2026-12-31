using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data;
using Portfolio.Models.Settings;
using Portfolio.Observability;
using Portfolio.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var isEfDesignTime = AppDomain.CurrentDomain.GetAssemblies()
    .Any(x => string.Equals(x.GetName().Name, "Microsoft.EntityFrameworkCore.Design", StringComparison.Ordinal));

builder.WebHost.ConfigureKestrel(options => { options.AddServerHeader = false; });

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Parse("10.0.0.0"), 8));
    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Parse("172.16.0.0"), 12));
    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Parse("192.168.0.0"), 16));
});

// Email settings
builder.Services.AddOptions<EmailSettings>()
    .Bind(builder.Configuration.GetSection("EmailSettings"))
    .Validate(settings =>
        !settings.Enabled ||
        (!string.IsNullOrWhiteSpace(settings.FromAddress) &&
         !string.IsNullOrWhiteSpace(settings.FromDisplayName) &&
         !string.IsNullOrWhiteSpace(settings.Host) &&
         settings.Port > 0 &&
         !string.IsNullOrWhiteSpace(settings.User) &&
         !string.IsNullOrWhiteSpace(settings.Password)),
        "EmailSettings is enabled but incomplete.")
    .ValidateOnStart();

builder.Services.AddOptions<AdminSettings>()
    .Bind(builder.Configuration.GetSection("Admin"))
    .Validate(settings => !settings.Enabled || !string.IsNullOrWhiteSpace(settings.Password), "Admin is enabled but password is missing.")
    .ValidateOnStart();

// Localization
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = new[] { new CultureInfo("pl"), new CultureInfo("en") };
    options.DefaultRequestCulture = new RequestCulture("pl");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
});

builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();

// Observability
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy())
    .AddCheck<CvPdfHealthCheck>("cv_pdf", tags: ["ready"]);

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        HttpLoggingFields.RequestPropertiesAndHeaders |
        HttpLoggingFields.ResponsePropertiesAndHeaders |
        HttpLoggingFields.Duration;
});

// Security
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "portfolio_admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Events.OnRedirectToLogin = context => Reject(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => Reject(context, StatusCodes.Status403Forbidden);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("admin", "true"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("admin-login", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("contact", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("visits", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("fun-leaderboard-submit", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 15,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

// App services
builder.Services.AddSingleton<IExperienceCalculator, ExperienceCalculator>();
builder.Services.AddTransient<ICvEmailSender, SmtpCvEmailSender>();
builder.Services.AddTransient<IContactEmailSender, SmtpContactEmailSender>();

var portfolioDbConnectionString = builder.Configuration.GetConnectionString("Portfolio");
if (!string.IsNullOrWhiteSpace(portfolioDbConnectionString))
{
    builder.Services.AddDbContext<PortfolioDbContext>(options =>
        options.UseSqlServer(
            portfolioDbConnectionString,
            sql => sql.EnableRetryOnFailure()));

    builder.Services.AddScoped<PortfolioDbMigrator>();
    builder.Services.AddScoped<PortfolioDbSeeder>();
    builder.Services.AddScoped<IPortfolioContentService, EfCorePortfolioContentService>();
}
else
{
    builder.Services.AddScoped<IPortfolioContentService, PortfolioContentService>();
}

var app = builder.Build();

if (!isEfDesignTime &&
    !app.Environment.IsEnvironment("Testing") &&
    !string.IsNullOrWhiteSpace(portfolioDbConnectionString))
{
    using var scope = app.Services.CreateScope();
    var migrator = scope.ServiceProvider.GetRequiredService<PortfolioDbMigrator>();
    await migrator.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<PortfolioDbSeeder>();
    await seeder.SeedAsync();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();

var locOptions = app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(locOptions.Value);

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";

        var csp = BuildCspHeaderValue(context.Request.IsHttps);
        context.Response.Headers["Content-Security-Policy"] = csp;

        return Task.CompletedTask;
    });

    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseHttpLogging();
}

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = WriteHealthResponse
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Name == "self",
    ResponseWriter = WriteHealthResponse
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponse
});

app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (!isEfDesignTime)
{
    app.Run();
}

static Task Reject(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
{
    context.Response.StatusCode = statusCode;
    return Task.CompletedTask;
}

static Task WriteHealthResponse(HttpContext context, Microsoft.Extensions.Diagnostics.HealthChecks.HealthReport report)
{
    context.Response.ContentType = "application/json; charset=utf-8";

    var payload = new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description
        })
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
}

static string BuildCspHeaderValue(bool isHttps)
{
    var directives = new List<string>
    {
        "default-src 'self'",
        "base-uri 'self'",
        "object-src 'none'",
        "frame-ancestors 'none'",
        "form-action 'self'",
        "img-src 'self' data: https:",
        "font-src 'self' data:",
        "connect-src 'self'",
        "style-src 'self' 'unsafe-inline'",
        "script-src 'self'"
    };

    if (isHttps)
    {
        directives.Add("upgrade-insecure-requests");
    }

    return string.Join("; ", directives);
}

public partial class Program { }
