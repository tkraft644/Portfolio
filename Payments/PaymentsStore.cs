using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data;
using Portfolio.Data.Entities;

namespace Portfolio.Payments;

public sealed class PaymentsConflictException : Exception;

public sealed record PaymentsState(PaymentsData Data, int Revision);

public sealed record PaymentsBackupInfo(int Id, string Name, DateTime CreatedAtUtc);

public sealed class PaymentsStore(PortfolioDbContext db)
{
    private const int KeptDailyBackups = 30;
    private const string DailyPrefix = "dzien-";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task<PaymentsState> LoadAsync(CancellationToken cancellationToken)
    {
        var document = await db.PaymentsDocuments.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return document is null
            ? new PaymentsState(new PaymentsData(), 0)
            : new PaymentsState(Parse(document.Json), document.Revision);
    }

    public async Task<int> SaveAsync(PaymentsData data, int expectedRevision, CancellationToken cancellationToken, string? backupReason = null)
    {
        var document = await db.PaymentsDocuments.SingleOrDefaultAsync(cancellationToken);
        if ((document?.Revision ?? 0) != expectedRevision)
        {
            throw new PaymentsConflictException();
        }

        var now = DateTime.UtcNow;
        if (document is null)
        {
            document = new PaymentsDocument { Id = PaymentsDocument.SingleId };
            db.PaymentsDocuments.Add(document);
        }
        else
        {
            await BackupAsync(document.Json, now, backupReason, cancellationToken);
        }

        document.Json = JsonSerializer.Serialize(data, JsonOptions);
        document.Revision = expectedRevision + 1;
        document.UpdatedAtUtc = now;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new PaymentsConflictException();
        }

        return document.Revision;
    }

    public async Task<IReadOnlyList<PaymentsBackupInfo>> BackupsAsync(CancellationToken cancellationToken) =>
        await db.PaymentsBackups.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new PaymentsBackupInfo(x.Id, x.Name, x.CreatedAtUtc))
            .Take(15)
            .ToListAsync(cancellationToken);

    public async Task<bool> RestoreAsync(int backupId, int expectedRevision, CancellationToken cancellationToken)
    {
        var backup = await db.PaymentsBackups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == backupId, cancellationToken);
        if (backup is null)
        {
            return false;
        }

        await SaveAsync(Parse(backup.Json), expectedRevision, cancellationToken, "przed-przywroceniem");
        return true;
    }

    private static PaymentsData Parse(string json) =>
        JsonSerializer.Deserialize<PaymentsData>(json, JsonOptions) ?? throw new JsonException("Pusty plik danych.");

    private async Task BackupAsync(string json, DateTime now, string? reason, CancellationToken cancellationToken)
    {
        if (reason is not null)
        {
            db.PaymentsBackups.Add(new PaymentsBackup { Name = $"{reason}-{now:yyyy-MM-dd-HHmmss}", Json = json, CreatedAtUtc = now });
            return;
        }

        var name = $"{DailyPrefix}{now:yyyy-MM-dd}";
        if (await db.PaymentsBackups.AnyAsync(x => x.Name == name, cancellationToken))
        {
            return;
        }

        db.PaymentsBackups.Add(new PaymentsBackup { Name = name, Json = json, CreatedAtUtc = now });
        var outdated = await db.PaymentsBackups
            .Where(x => x.Name.StartsWith(DailyPrefix))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip(KeptDailyBackups - 1)
            .ToListAsync(cancellationToken);
        db.PaymentsBackups.RemoveRange(outdated);
    }
}
