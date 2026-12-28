using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Portfolio.Hours;

namespace Portfolio.Controllers;

[Route("api/admin/hours")]
public class HoursApiController : AdminApiControllerBase
{
    private const long MaxImportBytes = 5 * 1024 * 1024;

    private HoursStore _store = default!;

    [NonAction]
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);
        if (context.Result is null)
        {
            _store = new HoursStore(Db);
        }
    }

    [NonAction]
    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception is HoursConflictException)
        {
            context.Result = Problem("Dane zmieniły się w innym oknie. Odśwież stronę.", statusCode: StatusCodes.Status409Conflict);
            context.ExceptionHandled = true;
        }
    }

    [HttpGet("month/{year:int:range(2000,2100)}/{month:int:range(1,12)}")]
    public async Task<ActionResult<MonthView>> Month(int year, int month, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        return MonthView.Create(state.Workbook, state.Revision, year, month);
    }

    [HttpGet("year/{year:int:range(2000,2100)}")]
    public async Task<ActionResult<YearView>> Year(int year, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        return YearView.Create(state.Workbook, year);
    }

    [HttpPut("days/{date}")]
    public async Task<ActionResult<MonthView>> SaveDay(DateOnly date, DayUpdate update, CancellationToken cancellationToken)
    {
        if (!IsSupported(date))
        {
            return BadRequest();
        }

        var state = await _store.LoadAsync(cancellationToken);
        var workbook = state.Workbook;
        var day = workbook.Day(date);
        day.Minutes = update.Minutes;
        day.Note = update.Note ?? string.Empty;
        day.Tickets = update.Tickets ?? string.Empty;
        day.Projects = update.Projects
            .Select(input => new ProjectEntry
            {
                Client = input.Client ?? string.Empty,
                Project = input.Project ?? string.Empty,
                Minutes = input.Minutes,
            })
            .ToList();
        foreach (var entry in day.Projects)
        {
            (entry.Client, entry.Project) = Catalog.Canonical(workbook, entry, entry.Client, entry.Project);
        }

        return await SaveAsync(workbook, state.Revision, update.Revision, date, cancellationToken);
    }

    [HttpPost("actions")]
    public async Task<ActionResult<MonthView>> Apply(DayAction action, CancellationToken cancellationToken)
    {
        if (!action.Dates.All(IsSupported))
        {
            return BadRequest();
        }

        var state = await _store.LoadAsync(cancellationToken);
        var workbook = state.Workbook;
        var days = action.Dates.Distinct().Select(workbook.Day).ToList();
        var client = action.Client?.Trim() ?? string.Empty;
        var project = action.Project?.Trim() ?? string.Empty;

        switch (action.Type)
        {
            case DayActionType.Kind when action.Kind is { } kind && Enum.IsDefined(kind):
                days.ForEach(day => workbook.SetKind(day, kind));
                break;
            case DayActionType.AddProjectTime when client.Length > 0 && project.Length > 0:
                days.ForEach(day => workbook.AddProjectTime(day, client, project));
                break;
            case DayActionType.WholeDay when client.Length > 0 && project.Length > 0:
                days.ForEach(day => workbook.SetWholeDay(day, client, project));
                break;
            case DayActionType.AddBlankProject:
                days.ForEach(workbook.AddBlankProject);
                break;
            case DayActionType.RemoveProject when action.Index is { } index && index >= 0 && index < days[0].Projects.Count:
                workbook.RemoveProject(days[0], days[0].Projects[index]);
                break;
            case DayActionType.CopyPrevious when workbook.PreviousWorkedDay(days[0].Date) is { } previous:
                workbook.CopyWork(previous, days[0]);
                break;
            case DayActionType.Tidy:
                days.ForEach(workbook.Tidy);
                break;
            default:
                return BadRequest();
        }

        return await SaveAsync(workbook, state.Revision, action.Revision, action.Dates[0], cancellationToken);
    }

    [HttpPost("rename")]
    public async Task<ActionResult<MonthView>> Rename(RenameRequest request, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        Catalog.Rename(state.Workbook, request.Client, request.Project, request.NewClient, request.NewProject);
        return await SaveAsync(state.Workbook, state.Revision, request.Revision, new DateOnly(request.Year, request.Month, 1), cancellationToken);
    }

    [HttpGet("settings")]
    public async Task<ActionResult<SettingsView>> Settings(CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        return SettingsView.Create(state.Workbook, state.Revision);
    }

    [HttpPut("settings")]
    public async Task<ActionResult<SettingsView>> SaveSettings(SettingsUpdate update, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        var data = state.Workbook.Data;
        data.PitRate = update.PitRate;
        data.ZusRate = update.ZusRate;
        data.VatRate = update.VatRate;
        data.Rates = update.Rates
            .GroupBy(rate => (rate.Year, rate.Month))
            .Select(group => new RateChange { Year = group.Key.Year, Month = group.Key.Month, Rate = group.Last().Rate })
            .ToList();
        data.FixedCosts = update.FixedCosts
            .Select(cost => new FixedCost { Name = cost.Name?.Trim() ?? string.Empty, Amount = cost.Amount })
            .ToList();
        var revision = await _store.SaveAsync(state.Workbook, update.Revision, cancellationToken);
        return SettingsView.Create(state.Workbook, revision);
    }

    [HttpGet("export/{year:int:range(2000,2100)}/{month:int:range(1,12)}/{format:regex(^(xlsx|pdf)$)}")]
    public async Task<IActionResult> ExportMonth(int year, int month, string format, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        var name = $"Godziny_pracy_{year}_{month:00}.{format}";
        return format == "pdf"
            ? File(Export.Pdf(state.Workbook, year, month), "application/pdf", name)
            : File(Export.Excel(state.Workbook, year, month), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    [HttpGet("data")]
    public async Task<IActionResult> Download(CancellationToken cancellationToken)
    {
        var json = await _store.CurrentJsonAsync(cancellationToken);
        return File(Encoding.UTF8.GetBytes(json), "application/json", "dane2.json");
    }

    [HttpPost("import")]
    [RequestSizeLimit(MaxImportBytes)]
    public async Task<IActionResult> Import([FromForm] int revision, IFormFile file, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
        var json = await reader.ReadToEndAsync(cancellationToken);
        try
        {
            await _store.ImportAsync(json, revision, cancellationToken);
        }
        catch (JsonException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        return NoContent();
    }

    [HttpGet("backups")]
    public async Task<ActionResult<IReadOnlyList<BackupInfo>>> Backups(CancellationToken cancellationToken) =>
        Ok(await _store.BackupsAsync(cancellationToken));

    [HttpPost("backups/{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, RevisionRequest request, CancellationToken cancellationToken) =>
        await _store.RestoreAsync(id, request.Revision, cancellationToken) ? NoContent() : NotFound();

    private static bool IsSupported(DateOnly date) => date.Year is >= 2000 and <= 2100;

    private async Task<ActionResult<MonthView>> SaveAsync(
        Workbook workbook,
        int loadedRevision,
        int clientRevision,
        DateOnly shown,
        CancellationToken cancellationToken)
    {
        if (clientRevision != loadedRevision)
        {
            throw new HoursConflictException();
        }

        var revision = await _store.SaveAsync(workbook, clientRevision, cancellationToken);
        return MonthView.Create(workbook, revision, shown.Year, shown.Month);
    }
}
