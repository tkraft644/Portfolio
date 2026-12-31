using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Models;
using Portfolio.Services;
using Xunit;

namespace Portfolio.Tests;

public class ContactMessageApiTests
{
    private sealed class FakeSender(bool enabled, bool fails) : IContactEmailSender
    {
        public List<(ContactMessageModel Message, string Recipient)> Sent { get; } = [];

        public bool IsEnabled => enabled;

        public Task SendAsync(ContactMessageModel message, string recipient, CancellationToken cancellationToken = default)
        {
            if (fails)
            {
                throw new InvalidOperationException("smtp");
            }

            Sent.Add((message, recipient));
            return Task.CompletedTask;
        }
    }

    private const string Text = "Dzień dobry, chciałbym porozmawiać.";

    [Theory]
    [InlineData(true, false, "Jan", "jan@example.com", Text, null, HttpStatusCode.NoContent, 1)]
    [InlineData(true, false, "Jan", "jan@example.com", Text, "http://spam", HttpStatusCode.NoContent, 0)]
    [InlineData(true, false, "J", "jan@example.com", Text, null, HttpStatusCode.BadRequest, 0)]
    [InlineData(true, false, "Jan", "not-an-email", Text, null, HttpStatusCode.BadRequest, 0)]
    [InlineData(true, false, "Jan", "Jan <jan@example.com>", Text, null, HttpStatusCode.BadRequest, 0)]
    [InlineData(true, false, "Jan", "jan@example.com", "krótko", null, HttpStatusCode.BadRequest, 0)]
    [InlineData(false, false, "Jan", "jan@example.com", Text, null, HttpStatusCode.Conflict, 0)]
    [InlineData(true, true, "Jan", "jan@example.com", Text, null, HttpStatusCode.BadGateway, 0)]
    public async Task SendMessage_ReturnsStatus(bool enabled, bool fails, string name, string email, string message, string? website, HttpStatusCode expected, int sent)
    {
        var sender = new FakeSender(enabled, fails);
        using var factory = new PortfolioWebApplicationFactory();
        using var client = CreateClient(factory, sender);
        await AdminApiFixture.RefreshTokenAsync(client);

        using var response = await client.PostAsJsonAsync("/api/portfolio/contact/message", new { name, email, message, website });

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(sent, sender.Sent.Count);
        Assert.All(sender.Sent, x => Assert.Contains('@', x.Recipient));
    }

    [Fact]
    public async Task SendMessage_WithoutAntiforgeryToken_IsRejected()
    {
        var sender = new FakeSender(true, false);
        using var factory = new PortfolioWebApplicationFactory();
        using var client = CreateClient(factory, sender);

        using var response = await client.PostAsJsonAsync("/api/portfolio/contact/message", new { name = "Jan", email = "jan@example.com", message = Text });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(sender.Sent);
    }

    private static HttpClient CreateClient(PortfolioWebApplicationFactory factory, IContactEmailSender sender) =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton(sender)))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}
