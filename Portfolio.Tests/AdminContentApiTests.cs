using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Portfolio.Tests;

public sealed class AdminContentApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    [Theory]
    [InlineData("/api/admin/content/profile")]
    [InlineData("/api/admin/content/education")]
    [InlineData("/api/admin/content/experience/1")]
    public async Task Anonymous_GetsUnauthorized(string path)
    {
        using var client = _admin.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_RequiresYearsPlaceholderInBio()
    {
        using var client = await _admin.SignInAsync();
        var profile = new Dictionary<string, object>
        {
            ["name"] = "Jan",
            ["role"] = "Dev",
            ["experienceStartDate"] = "2022-11-01",
            ["heroBackgroundUrl"] = "/",
            ["contactEmail"] = "jan@example.com",
            ["contactPhone"] = "1",
            ["aboutBioTemplatePl"] = "bez znacznika",
            ["aboutBioTemplateEn"] = "{0} years",
        };

        using var rejected = await client.PutAsJsonAsync("/api/admin/content/profile", profile);
        profile["aboutBioTemplatePl"] = "{0} lat";
        using var saved = await client.PutAsJsonAsync("/api/admin/content/profile", profile);
        var stored = await client.GetFromJsonAsync<JsonElement>("/api/admin/content/profile");

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal("Jan", stored.GetProperty("name").GetString());
    }

    [Fact]
    public async Task TextLists_AreReplacedAndValidated()
    {
        using var client = await _admin.SignInAsync();

        using var technologies = await client.PutAsJsonAsync("/api/admin/content/technologies", new { items = "C#\r\nVue 3\n\nc#" });
        using var unsafeLink = await client.PutAsJsonAsync("/api/admin/content/social-links", new { items = "Bad | javascript:alert(1)" });
        using var hobbies = await client.PutAsJsonAsync("/api/admin/content/hobbies", new { items = "Fotografia | Photography\nRower" });

        Assert.Equal(HttpStatusCode.NoContent, technologies.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unsafeLink.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, hobbies.StatusCode);
        Assert.Equal("C#\nVue 3", await ItemsAsync(client, "technologies"));
        Assert.Equal("Fotografia | Photography\nRower | Rower", await ItemsAsync(client, "hobbies"));
    }

    [Fact]
    public async Task Education_CanBeAddedOrderedEditedAndRemoved()
    {
        using var client = await _admin.SignInAsync();

        foreach (var school in new[] { "A", "B" })
        {
            using var created = await client.PostAsJsonAsync("/api/admin/content/education", new { schoolPl = school, schoolEn = school, from = "2020-01-01" });
            Assert.Equal(HttpStatusCode.NoContent, created.StatusCode);
        }

        var list = await client.GetFromJsonAsync<JsonElement>("/api/admin/content/education");
        var first = list[0].GetProperty("id").GetInt32();
        using var updated = await client.PutAsJsonAsync($"/api/admin/content/education/{first}", new { schoolPl = "A2", schoolEn = "A2", from = "2020-01-01", to = "2019-01-01" });
        using var removed = await client.DeleteAsync($"/api/admin/content/education/{first}");
        var after = await client.GetFromJsonAsync<JsonElement>("/api/admin/content/education");

        Assert.Equal(new[] { 10, 20 }, list.EnumerateArray().Select(x => x.GetProperty("sortOrder").GetInt32()));
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal("B", Assert.Single(after.EnumerateArray()).GetProperty("schoolPl").GetString());
    }

    [Fact]
    public async Task Experience_KeepsResponsibilitiesInOrder()
    {
        using var client = await _admin.SignInAsync();

        using var created = await client.PostAsJsonAsync("/api/admin/content/experience", new { company = "Firma", position = "Dev", from = "2024-02-01", responsibilities = "Pierwsza | First\nDruga | Second" });
        var list = await client.GetFromJsonAsync<JsonElement>("/api/admin/content/experience");
        var id = list[0].GetProperty("id").GetInt32();
        using var updated = await client.PutAsJsonAsync($"/api/admin/content/experience/{id}", new { company = "Firma", position = "Senior", from = "2024-02-01", responsibilities = "Trzecia | Third" });
        var item = await client.GetFromJsonAsync<JsonElement>($"/api/admin/content/experience/{id}");

        Assert.Equal(HttpStatusCode.NoContent, created.StatusCode);
        Assert.Equal(2, list[0].GetProperty("responsibilitiesCount").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("Senior", item.GetProperty("position").GetString());
        Assert.Equal("Trzecia | Third", item.GetProperty("responsibilities").GetString());
    }

    [Fact]
    public async Task MutationWithoutAntiforgeryToken_IsRejected()
    {
        using var client = await _admin.SignInAsync();
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");

        using var response = await client.DeleteAsync("/api/admin/content/education/1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<string?> ItemsAsync(HttpClient client, string list) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/admin/content/{list}")).GetProperty("items").GetString();
}
