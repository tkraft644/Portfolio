using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Data;
using Portfolio.Data.Entities;
using Xunit;

namespace Portfolio.Tests;

public sealed class AdminApiFixture : IDisposable
{
    public const string Password = "test-only-password";

    private readonly PortfolioWebApplicationFactory _baseFactory = new();

    public AdminApiFixture()
    {
        var databaseName = Guid.NewGuid().ToString();
        Factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Admin:Enabled", "true");
            builder.UseSetting("Admin:Password", Password);
            builder.ConfigureServices(services =>
                services.AddDbContext<PortfolioDbContext>(options => options.UseInMemoryDatabase(databaseName)));
        });
    }

    public WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        _baseFactory.Dispose();
    }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    public async Task<HttpClient> SignInAsync()
    {
        await SeedProfileAsync();
        var client = CreateClient();
        await RefreshTokenAsync(client);
        using var login = await client.PostAsJsonAsync("/api/admin/login", new { password = Password });
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        await RefreshTokenAsync(client);
        return client;
    }

    public static async Task RefreshTokenAsync(HttpClient client)
    {
        var payload = await client.GetFromJsonAsync<JsonElement>("/api/antiforgery");
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", payload.GetProperty("token").GetString());
    }

    private async Task SeedProfileAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();
        if (await db.Profiles.AnyAsync())
        {
            return;
        }

        db.Profiles.Add(new PortfolioProfileEntity
        {
            Name = "Test",
            Role = "Test",
            HeroBackgroundUrl = "/",
            AboutBioTemplatePl = "{0}",
            AboutBioTemplateEn = "{0}",
            ContactEmail = "test@example.com",
            ContactPhone = "0",
        });
        await db.SaveChangesAsync();
    }
}
