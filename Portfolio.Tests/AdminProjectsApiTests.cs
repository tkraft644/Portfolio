using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Data;
using Portfolio.Services;
using Xunit;

namespace Portfolio.Tests;

public sealed class AdminProjectsApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    [Theory]
    [InlineData("/api/admin/content/projects")]
    [InlineData("/api/admin/content/challenges")]
    public async Task Anonymous_GetsUnauthorized(string path)
    {
        using var client = _admin.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Projects_CanBeAddedReorderedEditedAndShownOnThePublicPage()
    {
        using var client = await _admin.SignInAsync();

        foreach (var title in new[] { "Pierwszy", "Drugi" })
        {
            using var created = await client.PostAsJsonAsync("/api/admin/content/projects", Project(title, "C#\r\n.NET\n\nc#"));
            Assert.Equal(HttpStatusCode.NoContent, created.StatusCode);
        }

        var ids = await IdsAsync(client, "projects");
        using var ordered = await client.PutAsJsonAsync("/api/admin/content/projects/order", new { ids = ids.AsEnumerable().Reverse() });
        using var updated = await client.PutAsJsonAsync($"/api/admin/content/projects/{ids[0]}", Project("Zmieniony", "Vue 3"));
        var item = await client.GetFromJsonAsync<JsonElement>($"/api/admin/content/projects/{ids[0]}");
        using var scope = _admin.Factory.Services.CreateScope();
        var page = new EfCorePortfolioContentService(
            scope.ServiceProvider.GetRequiredService<PortfolioDbContext>(),
            scope.ServiceProvider.GetRequiredService<IExperienceCalculator>()).GetProjectsModel();

        Assert.Equal(HttpStatusCode.NoContent, ordered.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("Vue 3", item.GetProperty("technologies").GetString());
        Assert.Equal(new[] { "Drugi", "Zmieniony" }, page.Projects.Select(x => x.TitlePl));
        Assert.Equal(new[] { "C#", ".NET" }, page.Projects[0].Technologies);
    }

    [Fact]
    public async Task Projects_RejectMissingFieldsLongTechnologiesAndStaleOrder()
    {
        using var client = await _admin.SignInAsync();

        using var empty = await client.PostAsJsonAsync("/api/admin/content/projects", Project("", "C#"));
        using var tooLong = await client.PostAsJsonAsync("/api/admin/content/projects", Project("Tytuł", new string('x', 121)));
        using var stale = await client.PutAsJsonAsync("/api/admin/content/projects/order", new { ids = new[] { int.MaxValue } });
        using var missing = await client.DeleteAsync($"/api/admin/content/projects/{int.MaxValue}");

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, stale.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Challenges_CanBeAddedEditedAndRemoved()
    {
        using var client = await _admin.SignInAsync();
        var before = await IdsAsync(client, "challenges");

        using var created = await client.PostAsJsonAsync("/api/admin/content/challenges", Challenge("Nowe"));
        var id = Assert.Single((await IdsAsync(client, "challenges")).Except(before));
        using var updated = await client.PutAsJsonAsync($"/api/admin/content/challenges/{id}", Challenge("Poprawione"));
        var item = await client.GetFromJsonAsync<JsonElement>($"/api/admin/content/challenges/{id}");
        using var removed = await client.DeleteAsync($"/api/admin/content/challenges/{id}");

        Assert.Equal(HttpStatusCode.NoContent, created.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("Poprawione", item.GetProperty("titlePl").GetString());
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(before, await IdsAsync(client, "challenges"));
    }

    private static object Project(string title, string technologies) =>
        new { company = "Firma", titlePl = title, titleEn = title, descriptionPl = "Opis", descriptionEn = "Description", technologies };

    private static object Challenge(string title) =>
        new { titlePl = title, titleEn = title, descriptionPl = "Opis", descriptionEn = "Description" };

    private static async Task<List<int>> IdsAsync(HttpClient client, string list) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/admin/content/{list}"))
        .EnumerateArray()
        .Select(x => x.GetProperty("id").GetInt32())
        .ToList();
}
