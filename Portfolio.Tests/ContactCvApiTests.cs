using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Services;
using Xunit;

namespace Portfolio.Tests;

public class ContactCvApiTests
{
    private sealed class FakeSender(bool enabled, bool fails) : ICvEmailSender
    {
        public List<string> Recipients { get; } = [];

        public bool IsEnabled => enabled;

        public Task SendCvAsync(string recipientEmail, CancellationToken cancellationToken = default)
        {
            if (fails)
            {
                throw new InvalidOperationException("smtp");
            }

            Recipients.Add(recipientEmail);
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData(true, false, "someone@example.com", HttpStatusCode.NoContent, 1)]
    [InlineData(true, false, "not-an-email", HttpStatusCode.BadRequest, 0)]
    [InlineData(false, false, "someone@example.com", HttpStatusCode.Conflict, 0)]
    [InlineData(true, true, "someone@example.com", HttpStatusCode.BadGateway, 0)]
    public async Task SendCv_ReturnsStatus(bool enabled, bool fails, string email, HttpStatusCode expected, int sent)
    {
        var sender = new FakeSender(enabled, fails);
        using var factory = new PortfolioWebApplicationFactory();
        using var client = CreateClient(factory, sender);
        await AdminApiFixture.RefreshTokenAsync(client);

        using var response = await client.PostAsJsonAsync("/api/portfolio/contact/cv", new { email });

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(sent, sender.Recipients.Count);
    }

    [Fact]
    public async Task SendCv_WithoutAntiforgeryToken_IsRejected()
    {
        var sender = new FakeSender(true, false);
        using var factory = new PortfolioWebApplicationFactory();
        using var client = CreateClient(factory, sender);

        using var response = await client.PostAsJsonAsync("/api/portfolio/contact/cv", new { email = "someone@example.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(sender.Recipients);
    }

    private static HttpClient CreateClient(PortfolioWebApplicationFactory factory, ICvEmailSender sender) =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton(sender)))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
