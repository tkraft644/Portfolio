using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Portfolio.Tests;

public sealed class VisitStatsApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    private static object View(Guid viewId, Guid visitId, int seconds, string path = "/projects") =>
        new { viewId, visitId, kind = "page", path, seconds, referrer = "google.com", device = "desktop", language = "pl" };

    private HttpClient Visitor(string agent = "Mozilla/5.0")
    {
        var client = _admin.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(agent);
        return client;
    }

    private async Task<JsonElement> StatsAsync()
    {
        using var admin = await _admin.SignInAsync();
        return await admin.GetFromJsonAsync<JsonElement>("/api/admin/stats?days=7");
    }

    [Fact]
    public async Task RepeatedReports_UpdateTheTimeOfOneView()
    {
        using var client = Visitor();
        var (viewId, visitId) = (Guid.NewGuid(), Guid.NewGuid());

        foreach (var seconds in new[] { 0, 42, 10 })
        {
            using var response = await client.PostAsJsonAsync("/api/visits", View(viewId, visitId, seconds));
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        var item = Assert.Single((await StatsAsync()).EnumerateArray());
        Assert.Equal(42, item.GetProperty("seconds").GetInt32());
        Assert.EndsWith("Z", item.GetProperty("createdAtUtc").GetString());
    }

    [Fact]
    public async Task RobotsTheAdminAndUnknownPages_AreNotCounted()
    {
        using var robot = Visitor("Googlebot/2.1");
        using var visitor = Visitor();
        using var admin = await _admin.SignInAsync();

        using var fromRobot = await robot.PostAsJsonAsync("/api/visits", View(Guid.NewGuid(), Guid.NewGuid(), 1));
        using var fromAdmin = await admin.PostAsJsonAsync("/api/visits", View(Guid.NewGuid(), Guid.NewGuid(), 1));
        using var unknown = await visitor.PostAsJsonAsync("/api/visits", View(Guid.NewGuid(), Guid.NewGuid(), 1, "/admin/hours"));

        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Empty((await StatsAsync()).EnumerateArray());
    }

    [Fact]
    public async Task Anonymous_CannotReadStats()
    {
        using var client = Visitor();

        using var response = await client.GetAsync("/api/admin/stats");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
