using Microsoft.AspNetCore.Http;
using System.Net;
using Xunit;

namespace Portfolio.Tests;

public class ForwardedHeadersTests : IClassFixture<PortfolioWebApplicationFactory>
{
    private const string TrustedProxy = "172.18.0.1";
    private const string UntrustedSender = "198.51.100.7";

    private readonly PortfolioWebApplicationFactory _factory;

    public ForwardedHeadersTests(PortfolioWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HttpsForwardedByTrustedProxy_IsTreatedAsHttps()
    {
        var context = await SendAsync(HttpMethods.Get, "/api/portfolio/summary", TrustedProxy, "203.0.113.10");

        Assert.True(context.Response.Headers.ContainsKey("Strict-Transport-Security"));
        Assert.Contains("upgrade-insecure-requests", context.Response.Headers["Content-Security-Policy"].ToString());
    }

    [Fact]
    public async Task HttpsForwardedByUntrustedSender_IsIgnored()
    {
        var context = await SendAsync(HttpMethods.Get, "/api/portfolio/summary", UntrustedSender, "203.0.113.10");

        Assert.False(context.Response.Headers.ContainsKey("Strict-Transport-Security"));
        Assert.DoesNotContain("upgrade-insecure-requests", context.Response.Headers["Content-Security-Policy"].ToString());
    }

    [Fact]
    public async Task RateLimit_IsCountedPerForwardedClient()
    {
        for (var i = 0; i < 5; i++)
        {
            await SendAsync(HttpMethods.Post, "/api/portfolio/contact/cv", TrustedProxy, "203.0.113.20");
        }

        var sameClient = await SendAsync(HttpMethods.Post, "/api/portfolio/contact/cv", TrustedProxy, "203.0.113.20");
        var otherClient = await SendAsync(HttpMethods.Post, "/api/portfolio/contact/cv", TrustedProxy, "203.0.113.21");

        Assert.Equal(StatusCodes.Status429TooManyRequests, sameClient.Response.StatusCode);
        Assert.NotEqual(StatusCodes.Status429TooManyRequests, otherClient.Response.StatusCode);
    }

    private Task<HttpContext> SendAsync(string method, string path, string senderIp, string clientIp) =>
        _factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(senderIp);
            context.Request.Method = method;
            context.Request.Scheme = "http";
            context.Request.Host = new HostString("tomaszkraft.pl");
            context.Request.Path = path;
            context.Request.Headers["X-Forwarded-Proto"] = "https";
            context.Request.Headers["X-Forwarded-For"] = clientIp;
        });
}
