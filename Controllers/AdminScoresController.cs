using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Portfolio.Models;

namespace Portfolio.Controllers;

[Route("api/admin/scores")]
public class AdminScoresController : AdminApiControllerBase
{
    private const int Limit = 200;

    [HttpGet]
    public async Task<IActionResult> Scores(CancellationToken cancellationToken)
    {
        var items = await Db.GameScores
            .AsNoTracking()
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.CreatedAtUtc)
            .Take(Limit)
            .Select(x => new AdminScoreListItem
            {
                Id = x.Id,
                PlayerName = x.PlayerName,
                Score = x.Score,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteScore(int id, CancellationToken cancellationToken)
    {
        var score = await Db.GameScores.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (score is null)
        {
            return NotFound();
        }

        Db.GameScores.Remove(score);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
