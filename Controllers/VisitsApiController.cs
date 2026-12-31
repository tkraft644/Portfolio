using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data;
using Portfolio.Data.Entities;
using Portfolio.Models;

namespace Portfolio.Controllers;

[ApiController]
[Route("api/visits")]
public partial class VisitsApiController : ControllerBase
{
    private const int LongestViewSeconds = 30 * 60;

    [GeneratedRegex("bot|crawl|spider|headless|lighthouse|preview", RegexOptions.IgnoreCase)]
    private static partial Regex Robot();

    [HttpPost]
    [EnableRateLimiting("visits")]
    public async Task<IActionResult> Record(VisitModel visit, [FromServices] IAuthorizationService authorization, CancellationToken cancellationToken)
    {
        var db = HttpContext.RequestServices.GetService<PortfolioDbContext>();
        if (db is null ||
            visit.ViewId == Guid.Empty ||
            visit.VisitId == Guid.Empty ||
            Robot().IsMatch(Request.Headers.UserAgent.ToString()) ||
            (await authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded)
        {
            return NoContent();
        }

        var seconds = Math.Clamp(visit.Seconds, 0, LongestViewSeconds);
        var stored = await db.VisitEvents.SingleOrDefaultAsync(x => x.ViewId == visit.ViewId, cancellationToken);
        if (stored is null)
        {
            db.VisitEvents.Add(new VisitEvent
            {
                ViewId = visit.ViewId,
                VisitId = visit.VisitId,
                Kind = visit.Kind,
                Path = visit.Path,
                Seconds = seconds,
                Referrer = string.IsNullOrWhiteSpace(visit.Referrer) ? null : visit.Referrer.Trim(),
                Device = visit.Device,
                Language = visit.Language,
                CreatedAtUtc = DateTime.UtcNow
            });
        }
        else if (stored.VisitId == visit.VisitId)
        {
            stored.Seconds = Math.Max(stored.Seconds, seconds);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
        }

        return NoContent();
    }
}
