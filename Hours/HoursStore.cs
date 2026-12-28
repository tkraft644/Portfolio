using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data;
using Portfolio.Data.Entities;

namespace Portfolio.Hours;

public sealed class HoursConflictException : Exception;

public sealed record HoursState(Workbook Workbook, int Revision);

public sealed record BackupInfo(int Id, string Name, DateTime CreatedAtUtc);

public sealed class HoursStore(PortfolioDbContext db)
{
    private const int KeptDailyBackups = 30;
    private const string DailyPrefix = "dzien-";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<HoursState> LoadAsync(CancellationToken cancellationToken)
    {
        var document = await db.HoursDocuments.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return document is null
            ? new HoursState(new Workbook(new HoursData()), 0)
            : new HoursState(new Workbook(Parse(document.Json)), document.Revision);
    }

    public async Task<int> SaveAsync(Workbook workbook, int expectedRevision, CancellationToken cancellationToken, string? backupReason = null)
    {
        var json = Serialize(workbook.Snapshot());
        var document = await db.HoursDocuments.SingleOrDefaultAsync(cancellationToken);
        if ((document?.Revision ?? 0) != expectedRevision)
        {
            throw new HoursConflictException();
        }

        var now = DateTime.UtcNow;
        if (document is null)
        {
            document = new HoursDocument { Id = HoursDocument.SingleId };
            db.HoursDocuments.Add(document);
        }
        else
        {
            await BackupAsync(document.Json, now, backupReason, cancellationToken);
        }

        document.Json = json;
        document.Revision = expectedRevision + 1;
        document.UpdatedAtUtc = now;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new HoursConflictException();
        }

        return document.Revision;
    }

    public async Task<string> CurrentJsonAsync(CancellationToken cancellationToken) =>
        Serialize((await LoadAsync(cancellationToken)).Workbook.Snapshot());

    public async Task<IReadOnlyList<BackupInfo>> BackupsAsync(CancellationToken cancellationToken) =>
        await db.HoursBackups.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new BackupInfo(x.Id, x.Name, x.CreatedAtUtc))
            .Take(20)
            .ToListAsync(cancellationToken);

    public async Task<bool> RestoreAsync(int backupId, int expectedRevision, CancellationToken cancellationToken)
    {
        var backup = await db.HoursBackups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == backupId, cancellationToken);
        if (backup is null)
        {
            return false;
        }

        await SaveAsync(new Workbook(Parse(backup.Json)), expectedRevision, cancellationToken, "przed-przywroceniem");
        return true;
    }

    public Task ImportAsync(string json, int expectedRevision, CancellationToken cancellationToken) =>
        SaveAsync(new Workbook(ParseImport(json)), expectedRevision, cancellationToken, "przed-importem");

    public static HoursData ParseImport(string json)
    {
        using (var probe = JsonDocument.Parse(json))
        {
            var root = probe.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("Version", out var version)
                || version.ValueKind != JsonValueKind.Number
                || version.GetInt32() != 2
                || !root.TryGetProperty("Days", out var days)
                || days.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("To nie jest plik dane2.json z aplikacji Godziny pracy.");
            }
        }

        var data = Parse(json);
        if (data.Rates is null
            || data.FixedCosts is null
            || data.Rates.Any(rate => rate is null || rate.Month is < 1 or > 12)
            || data.FixedCosts.Any(cost => cost?.Name is null)
            || data.Days.Any(day => day?.Projects is null
                || day.Note is null
                || day.Tickets is null
                || day.Projects.Any(entry => entry?.Client is null || entry.Project is null)))
        {
            throw new JsonException("Plik ma brakujące lub błędne pola.");
        }

        return data;
    }

    private static HoursData Parse(string json) =>
        JsonSerializer.Deserialize<HoursData>(json, JsonOptions) ?? throw new JsonException("Pusty plik danych.");

    private static string Serialize(HoursData data) => JsonSerializer.Serialize(data, JsonOptions);

    private async Task BackupAsync(string json, DateTime now, string? reason, CancellationToken cancellationToken)
    {
        if (reason is not null)
        {
            db.HoursBackups.Add(new HoursBackup { Name = $"{reason}-{now:yyyy-MM-dd-HHmmss}", Json = json, CreatedAtUtc = now });
            return;
        }

        var name = $"{DailyPrefix}{now:yyyy-MM-dd}";
        if (await db.HoursBackups.AnyAsync(x => x.Name == name, cancellationToken))
        {
            return;
        }

        db.HoursBackups.Add(new HoursBackup { Name = name, Json = json, CreatedAtUtc = now });
        var outdated = await db.HoursBackups
            .Where(x => x.Name.StartsWith(DailyPrefix))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip(KeptDailyBackups - 1)
            .ToListAsync(cancellationToken);
        db.HoursBackups.RemoveRange(outdated);
    }
}
