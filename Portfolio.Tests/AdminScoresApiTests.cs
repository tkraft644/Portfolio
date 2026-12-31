using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Portfolio.Tests;

public sealed class AdminScoresApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    [Fact]
    public async Task Anonymous_CannotListOrDeleteScores()
    {
        using var client = _admin.CreateClient();
        await AdminApiFixture.RefreshTokenAsync(client);

        using var list = await client.GetAsync("/api/admin/scores");
        using var delete = await client.DeleteAsync("/api/admin/scores/1");

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task DeletedScore_DisappearsFromThePublicLeaderboard()
    {
        using var client = await _admin.SignInAsync();
        foreach (var (name, score) in new[] { ("Słaby", 10), ("Obraźliwy", 999) })
        {
            using var created = await client.PostAsJsonAsync("/api/fun/leaderboard", new { playerName = name, score });
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        }

        var list = await client.GetFromJsonAsync<JsonElement>("/api/admin/scores");
        var id = list[0].GetProperty("id").GetInt32();
        using var removed = await client.DeleteAsync($"/api/admin/scores/{id}");
        using var again = await client.DeleteAsync($"/api/admin/scores/{id}");
        var board = await client.GetFromJsonAsync<JsonElement>("/api/fun/leaderboard");

        Assert.Equal("Obraźliwy", list[0].GetProperty("playerName").GetString());
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal("Słaby", Assert.Single(board.EnumerateArray()).GetProperty("playerName").GetString());
    }
}
