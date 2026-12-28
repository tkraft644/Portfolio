using System.Xml;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Portfolio.Hours;
using Portfolio.Payments;

namespace Portfolio.Controllers;

[Route("api/admin/payments")]
public class PaymentsApiController : AdminApiControllerBase
{
    private const long MaxImportBytes = 2 * 1024 * 1024;

    private PaymentsStore _store = default!;

    [NonAction]
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);
        if (context.Result is null)
        {
            _store = new PaymentsStore(Db);
        }
    }

    [NonAction]
    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception is PaymentsConflictException)
        {
            context.Result = Problem("Dane zmieniły się w innym oknie. Odśwież stronę.", statusCode: StatusCodes.Status409Conflict);
            context.ExceptionHandled = true;
        }
    }

    [HttpGet]
    public async Task<PaymentsView> Get(CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        PaymentsHours.Apply(state.Data.Months, await HoursAsync(cancellationToken));
        return new PaymentsView(state.Revision, state.Data.Months);
    }

    [HttpPut("months/{year:int:range(2000,2100)}/{month:int:range(1,12)}")]
    public async Task<ActionResult<MonthSaved>> SaveMonth(int year, int month, MonthUpdate update, CancellationToken cancellationToken)
    {
        if (!update.Month.IsComplete)
        {
            return BadRequest();
        }

        var state = await _store.LoadAsync(cancellationToken);
        update.Month.Year = year;
        update.Month.Month = month;
        PaymentsHours.Apply([update.Month], await HoursAsync(cancellationToken));
        state.Data.Put(update.Month);
        var revision = await _store.SaveAsync(state.Data, update.Revision, cancellationToken);
        return new MonthSaved(revision, update.Month.Norm);
    }

    [HttpDelete("months/{year:int:range(2000,2100)}/{month:int:range(1,12)}")]
    public async Task<ActionResult<RevisionView>> DeleteMonth(int year, int month, PaymentsRevision request, CancellationToken cancellationToken)
    {
        var state = await _store.LoadAsync(cancellationToken);
        if (!state.Data.Remove(year, month))
        {
            return NotFound();
        }

        return new RevisionView(await _store.SaveAsync(state.Data, request.Revision, cancellationToken, "przed-usunieciem"));
    }

    [HttpPost("import")]
    [RequestSizeLimit(MaxImportBytes)]
    public async Task<ActionResult<PaymentsView>> Import([FromForm] int revision, IFormFile file, CancellationToken cancellationToken)
    {
        IReadOnlyList<PaymentMonth> months;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        try
        {
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;
            months = PaymentsImport.Read(buffer, today);
        }
        catch (SpreadsheetException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (Exception exception) when (exception is InvalidDataException or XmlException or KeyNotFoundException or ArgumentException or OverflowException or NullReferenceException)
        {
            return Problem("Nie udało się odczytać pliku Excel (.xlsx).", statusCode: StatusCodes.Status400BadRequest);
        }

        var state = await _store.LoadAsync(cancellationToken);
        PaymentsHours.Link(months, today);
        foreach (var month in months)
        {
            state.Data.Put(month);
        }

        PaymentsHours.Apply(state.Data.Months, await HoursAsync(cancellationToken));

        var saved = await _store.SaveAsync(state.Data, revision, cancellationToken, "przed-importem");
        return new PaymentsView(saved, state.Data.Months);
    }

    [HttpGet("backups")]
    public async Task<ActionResult<IReadOnlyList<PaymentsBackupInfo>>> Backups(CancellationToken cancellationToken) =>
        Ok(await _store.BackupsAsync(cancellationToken));

    [HttpPost("backups/{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, PaymentsRevision request, CancellationToken cancellationToken) =>
        await _store.RestoreAsync(id, request.Revision, cancellationToken) ? NoContent() : NotFound();

    private async Task<Workbook> HoursAsync(CancellationToken cancellationToken) =>
        (await new HoursStore(Db).LoadAsync(cancellationToken)).Workbook;
}
