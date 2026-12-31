using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Portfolio.Controllers;

[Route("api/admin/stats")]
public class AdminStatsController : AdminApiControllerBase
{
    private const int Limit = 20000;
    private const int KeptDays = 365;

    [HttpGet]
    public async Task<IActionResult> Events([FromQuery] int days = 30, CancellationToken cancellationToken = default)
    {
        var expired = DateTime.UtcNow.AddDays(-KeptDays);
        var old = await Db.VisitEvents.Where(x => x.CreatedAtUtc < expired).Take(1000).ToListAsync(cancellationToken);
        if (old.Count > 0)
        {
            Db.VisitEvents.RemoveRange(old);
            await Db.SaveChangesAsync(cancellationToken);
        }

        var since = DateTime.UtcNow.AddDays(-Math.Clamp(days, 1, KeptDays));
        var events = await Db.VisitEvents
            .AsNoTracking()
            .Where(x => x.CreatedAtUtc >= since)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(Limit)
            .Select(x => new
            {
                x.VisitId,
                x.Kind,
                x.Path,
                x.Seconds,
                x.Referrer,
                x.Device,
                x.Language,
                CreatedAtUtc = DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc)
            })
            .ToListAsync(cancellationToken);

        return Ok(events);
    }
}
