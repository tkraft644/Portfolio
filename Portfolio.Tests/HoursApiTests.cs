using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Portfolio.Tests;

public sealed class HoursApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    [Fact]
    public async Task Anonymous_GetsUnauthorizedInsteadOfData()
    {
        using var client = _admin.CreateClient();

        using var response = await client.GetAsync("/api/admin/hours/month/2026/3");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Session_ReportsAdminStateBeforeAndAfterLogin()
    {
        using var anonymous = _admin.CreateClient();
        var before = await GetJsonAsync(anonymous, "/api/session");
        using var client = await _admin.SignInAsync();
        var after = await GetJsonAsync(client, "/api/session");

        Assert.True(before.GetProperty("adminEnabled").GetBoolean());
        Assert.False(before.GetProperty("isAdmin").GetBoolean());
        Assert.True(after.GetProperty("isAdmin").GetBoolean());

        using var logout = await client.PostAsync("/api/admin/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.False((await GetJsonAsync(client, "/api/session")).GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task WrongPassword_IsRejected_AndLoginIsRateLimited()
    {
        using var client = _admin.CreateClient();
        await AdminApiFixture.RefreshTokenAsync(client);
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 6; i++)
        {
            using var response = await client.PostAsJsonAsync("/api/admin/login", new { password = "wrong" });
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.BadRequest, statuses[0]);
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[5]);
    }

    [Fact]
    public async Task MutationWithoutAntiforgeryToken_IsRejected()
    {
        using var client = await _admin.SignInAsync();
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");

        using var response = await client.PostAsJsonAsync("/api/admin/hours/actions", new
        {
            revision = 0,
            type = "WholeDay",
            dates = new[] { "2026-03-02" },
            client = "A",
            project = "x",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ImportedData_IsShownEditedAndExported()
    {
        using var client = await _admin.SignInAsync();
        const string file = """
            {"Version":2,"PitRate":12,"ZusRate":9,"VatRate":23,
             "Rates":[{"Year":2026,"Month":1,"Rate":100}],"FixedCosts":[{"Name":"Test","Amount":10}],
             "Days":[{"Date":"2026-03-02","Kind":"Work","Minutes":480,"Note":"n","Tickets":"T-1",
                      "Projects":[{"Client":"Acme","Project":"Web","Minutes":480}]}]}
            """;

        using var form = new MultipartFormDataContent
        {
            { new StringContent("0"), "revision" },
            { new StringContent(file, Encoding.UTF8, "application/json"), "file", "dane2.json" },
        };
        using var imported = await client.PostAsync("/api/admin/hours/import", form);
        Assert.Equal(HttpStatusCode.NoContent, imported.StatusCode);

        var month = await GetJsonAsync(client, "/api/admin/hours/month/2026/3");
        Assert.Equal(800, month.GetProperty("stats").GetProperty("net").GetDecimal());
        Assert.Equal(1, month.GetProperty("revision").GetInt32());

        using var saved = await client.PutAsJsonAsync("/api/admin/hours/days/2026-03-03", new
        {
            revision = 1,
            projects = new[] { new { client = "acme", project = "web", minutes = 120 } },
        });
        saved.EnsureSuccessStatusCode();
        var after = await saved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1000, after.GetProperty("stats").GetProperty("net").GetDecimal());
        var third = after.GetProperty("days")[2].GetProperty("projects")[0];
        Assert.Equal("Acme", third.GetProperty("client").GetString());

        using var stale = await client.PutAsJsonAsync("/api/admin/hours/days/2026-03-03", new { revision = 1 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        using var timeOff = await client.PostAsJsonAsync("/api/admin/hours/actions", new
        {
            revision = 2,
            type = "Kind",
            kind = "TimeOff",
            dates = new[] { "2026-03-04" },
        });
        timeOff.EnsureSuccessStatusCode();
        var offMonth = await timeOff.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(480, offMonth.GetProperty("stats").GetProperty("timeOff").GetInt32());

        using var excel = await client.GetAsync("/api/admin/hours/export/2026/3/xlsx");
        excel.EnsureSuccessStatusCode();
        Assert.Contains("no-store", excel.Headers.CacheControl!.ToString());

        var backups = await GetJsonAsync(client, "/api/admin/hours/backups");
        Assert.StartsWith("dzien-", backups[0].GetProperty("name").GetString());
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string path) =>
        await client.GetFromJsonAsync<JsonElement>(path);
}
