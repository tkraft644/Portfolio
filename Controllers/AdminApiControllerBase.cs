using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Portfolio.Data;
using Portfolio.Models.Settings;

namespace Portfolio.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[AutoValidateAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public abstract class AdminApiControllerBase : ControllerBase, IActionFilter
{
    protected PortfolioDbContext Db => HttpContext.RequestServices.GetRequiredService<PortfolioDbContext>();

    [NonAction]
    public virtual void OnActionExecuting(ActionExecutingContext context)
    {
        var settings = HttpContext.RequestServices.GetRequiredService<IOptions<AdminSettings>>().Value;
        if (!settings.IsAvailable)
        {
            context.Result = NotFound();
        }
        else if (HttpContext.RequestServices.GetService<PortfolioDbContext>() is null)
        {
            context.Result = Problem("Baza danych nie jest skonfigurowana.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [NonAction]
    public virtual void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
