using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Portfolio.Tests;

public sealed class PaymentsApiTests : IDisposable
{
    private readonly AdminApiFixture _admin = new();

    public void Dispose() => _admin.Dispose();

    [Fact]
    public async Task Anonymous_GetsUnauthorizedInsteadOfData()
    {
        using var client = _admin.CreateClient();

        using var response = await client.GetAsync("/api/admin/payments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Month_IsSavedEditedDeletedAndRestored()
    {
        using var client = await _admin.SignInAsync();
        var month = new
        {
            year = 2000,
            month = 1,
            incomes = new[] { new { name = "Praca", amount = 1000m, hours = 10m, rate = 100m, taxed = true } },
            @fixed = new[] { new { name = "Czynsz", amount = 500m, account = "Konto A", status = "Paid" } },
            variable = new[] { new { name = "Podatek", amount = 120m, percent = 12m, status = "Company" } },
        };

        using var saved = await client.PutAsJsonAsync("/api/admin/payments/months/2026/3", new { revision = 0, month });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        using var stale = await client.PutAsJsonAsync("/api/admin/payments/months/2026/3", new { revision = 0, month });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var view = await GetAsync(client);
        var stored = view.GetProperty("months")[0];
        Assert.Equal(1, view.GetProperty("revision").GetInt32());
        Assert.Equal(2026, stored.GetProperty("year").GetInt32());
        Assert.Equal(3, stored.GetProperty("month").GetInt32());
        Assert.Equal("Paid", stored.GetProperty("fixed")[0].GetProperty("status").GetString());
        Assert.Equal(12m, stored.GetProperty("variable")[0].GetProperty("percent").GetDecimal());

        using var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/payments/months/2026/3")
        {
            Content = JsonContent.Create(new { revision = 1 }),
        };
        using var deleted = await client.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(0, (await GetAsync(client)).GetProperty("months").GetArrayLength());

        var backups = await client.GetFromJsonAsync<JsonElement>("/api/admin/payments/backups");
        var backup = backups.EnumerateArray().First(x => x.GetProperty("name").GetString()!.StartsWith("przed-usunieciem"));
        using var restored = await client.PostAsJsonAsync($"/api/admin/payments/backups/{backup.GetProperty("id").GetInt32()}/restore", new { revision = 2 });
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);
        Assert.Equal(1, (await GetAsync(client)).GetProperty("months").GetArrayLength());
    }

    [Fact]
    public async Task LinkedIncome_TakesThePreviousMonthNormFromWorkHours()
    {
        using var client = await _admin.SignInAsync();
        var month = new { year = 2026, month = 3, incomes = new[] { new { name = "Praca", hours = 1m, rate = 100m, fromHours = true } } };

        using var saved = await client.PutAsJsonAsync("/api/admin/payments/months/2026/3", new { revision = 0, month });
        Assert.Equal(160m, (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("norm").GetDecimal());

        using var dayOff = await client.PostAsJsonAsync("/api/admin/hours/actions", new
        {
            revision = 0,
            type = "Kind",
            kind = "TimeOff",
            dates = new[] { "2026-02-02" },
        });
        Assert.Equal(HttpStatusCode.OK, dayOff.StatusCode);

        var income = (await GetAsync(client)).GetProperty("months")[0].GetProperty("incomes")[0];
        Assert.Equal((152m, 15200m), (income.GetProperty("hours").GetDecimal(), income.GetProperty("amount").GetDecimal()));
    }

    [Fact]
    public async Task Import_LinksOwnHourlyIncomeOnlyFromTheCurrentMonth()
    {
        using var client = await _admin.SignInAsync();
        var cells = new Dictionary<string, string>
        {
            ["B2"] = "Godziny robocze", ["B3"] = "Ktoś", ["C3"] = "Firma",
            ["B4"] = "10", ["C4"] = "100", ["B5"] = "=B4*30|300", ["C5"] = "=50*C4|5000",
            ["E2"] = "Koszty stałe", ["H2"] = "Koszty zmienne", ["H3"] = "Podatek", ["I3"] = "=C5*12%|600",
        };

        using var response = await ImportAsync(client, Workbook(("Marzec 2000", cells), ("Marzec 2099", cells)));
        var months = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("months");

        var past = months[0].GetProperty("incomes");
        Assert.False(past[1].GetProperty("fromHours").GetBoolean());
        Assert.Equal(100m, past[1].GetProperty("hours").GetDecimal());
        var future = months[1].GetProperty("incomes");
        Assert.False(future[0].GetProperty("fromHours").GetBoolean());
        Assert.True(future[1].GetProperty("fromHours").GetBoolean());
        Assert.Equal(months[1].GetProperty("norm").GetDecimal(), future[1].GetProperty("hours").GetDecimal());
    }

    [Fact]
    public async Task Import_LeavesPlannedTransfersOfTheCurrentBalanceUnconfirmed()
    {
        using var client = await _admin.SignInAsync();
        Dictionary<string, string> Cells(string balance) => new()
        {
            ["E2"] = "Koszty stałe", ["H2"] = "Koszty zmienne", ["H3"] = "Skarbonka", ["I3"] = "100",
            ["K8"] = "Oszczędnościowe", ["K9"] = "=I3|100",
            ["K14"] = "Konto oszczędnościowe", ["L15"] = balance,
        };

        using var response = await ImportAsync(client, Workbook(("Marzec 2000", Cells("500")), ("Marzec 2099", Cells("='Marzec 2000'!L15+K9|600"))));
        var months = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("months");

        Assert.Equal(500m, months[0].GetProperty("savingsStart").GetDecimal());
        Assert.Equal(JsonValueKind.Null, months[1].GetProperty("savingsStart").ValueKind);
    }

    [Theory]
    [InlineData("""{"revision":0,"month":{"fixed":[null]}}""")]
    [InlineData("""{"revision":0,"month":{"fixed":[{"name":"x","amount":-1}]}}""")]
    [InlineData("""{"revision":0,"month":{"fixed":[{"name":"x","status":"Nieznany"}]}}""")]
    [InlineData("""{"revision":0}""")]
    public async Task BrokenMonth_IsRejected(string body)
    {
        using var client = await _admin.SignInAsync();

        using var response = await client.PutAsync("/api/admin/payments/months/2026/3", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, (await GetAsync(client)).GetProperty("revision").GetInt32());
    }

    [Fact]
    public async Task Spreadsheet_IsImportedWithMarksAccountsTaxesAndSavings()
    {
        using var client = await _admin.SignInAsync();
        var workbook = Workbook(
            ("Luty 2026 ", new Dictionary<string, string>
            {
                ["B2"] = "Godziny robocze", ["B3"] = "Etat", ["C3"] = "Firma",
                ["B4"] = "-", ["C4"] = "100", ["B5"] = "2000", ["C5"] = "=50*C4|5000",
                ["E2"] = "Koszty stałe", ["E3"] = "Czynsz", ["F3"] = "1500", ["G3"] = "x",
                ["E4"] = "Leasing", ["F4"] = "300", ["G4"] = "fir", ["E5"] = "Prąd", ["F5"] = "100",
                ["H2"] = "Koszty zmienne", ["H3"] = "Podatek", ["I3"] = "=C5*12%|600",
                ["H4"] = "VAT", ["I4"] = "=(C5*23%)|1150", ["H5"] = "Skarbonka", ["I5"] = "400", ["H6"] = "30500", ["H11"] = "Wyjazd", ["I11"] = "70",
                ["K2"] = "Firmowe", ["K3"] = "=F4+I3+I4|2050", ["K5"] = "Na PKO", ["K6"] = "=F3|1500",
                ["K8"] = "Oszczędnościowe", ["K9"] = "=I5|400",
                ["B8"] = "ZOSTAJE", ["B9"] = "=B6-SUM(F3:F9)-SUM(I3:I9)+I4|4100",
                ["K14"] = "Konto oszczędnościowe", ["L15"] = "900",
            }),
            ("Marzec 2026", new Dictionary<string, string>
            {
                ["E2"] = "Koszty stałe", ["H2"] = "Koszty zmienne", ["H3"] = "Skarbonka", ["I3"] = "100",
                ["K8"] = "Oszczędnościowe", ["K9"] = "=I3|100",
                ["K14"] = "Konto oszczędnościowe", ["L15"] = "='Luty 2026 '!L15+K9|1000",
            }),
            ("Notatki", new Dictionary<string, string> { ["A1"] = "cokolwiek" }));

        using var response = await ImportAsync(client, workbook);
        var view = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, view.GetProperty("months").GetArrayLength());
        var february = view.GetProperty("months")[0];
        var incomes = february.GetProperty("incomes");
        Assert.Equal(("Etat", 2000m, false), (incomes[0].GetProperty("name").GetString(), incomes[0].GetProperty("amount").GetDecimal(), incomes[0].GetProperty("taxed").GetBoolean()));
        Assert.Equal((100m, 50m, true), (incomes[1].GetProperty("hours").GetDecimal(), incomes[1].GetProperty("rate").GetDecimal(), incomes[1].GetProperty("taxed").GetBoolean()));
        Assert.Equal(
            ["Czynsz|Paid|PKO", "Leasing|Company|Firmowe", "Prąd|Open|"],
            february.GetProperty("fixed").EnumerateArray().Select(Describe));
        Assert.Equal(
            ["Podatek|Open|Firmowe", "VAT|Open|Firmowe", "Skarbonka|Open|Oszczędnościowe", "Wyjazd|Open|"],
            february.GetProperty("variable").EnumerateArray().Select(Describe));
        Assert.Equal(12m, february.GetProperty("variable")[0].GetProperty("percent").GetDecimal());
        Assert.True(february.GetProperty("variable")[1].GetProperty("outsideBudget").GetBoolean());
        Assert.False(february.GetProperty("variable")[0].GetProperty("outsideBudget").GetBoolean());
        Assert.True(february.GetProperty("variable")[3].GetProperty("outsideBudget").GetBoolean());
        Assert.Equal(900m, february.GetProperty("savingsStart").GetDecimal());
        Assert.Equal(1000m, view.GetProperty("months")[1].GetProperty("savingsStart").GetDecimal());
    }

    [Fact]
    public async Task UnreadableFile_IsRejectedWithMessage()
    {
        using var client = await _admin.SignInAsync();

        using var response = await ImportAsync(client, Encoding.UTF8.GetBytes("nie excel"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Excel", await response.Content.ReadAsStringAsync());
    }

    private static string Describe(JsonElement item) =>
        $"{item.GetProperty("name").GetString()}|{item.GetProperty("status").GetString()}|{item.GetProperty("account").GetString()}";

    private static Task<JsonElement> GetAsync(HttpClient client) => client.GetFromJsonAsync<JsonElement>("/api/admin/payments");

    private static async Task<HttpResponseMessage> ImportAsync(HttpClient client, byte[] file)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("0"), "revision" },
            { new ByteArrayContent(file), "file", "test.xlsx" },
        };
        return await client.PostAsync("/api/admin/payments/import", form);
    }

    private static byte[] Workbook(params (string Name, Dictionary<string, string> Cells)[] sheets)
    {
        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            void Add(string path, string content)
            {
                using var writer = new StreamWriter(archive.CreateEntry(path).Open());
                writer.Write(content);
            }

            var names = string.Concat(sheets.Select((sheet, i) =>
                $"<sheet name=\"{SecurityElement.Escape(sheet.Name)}\" sheetId=\"{i + 1}\" r:id=\"r{i + 1}\"/>"));
            Add("xl/workbook.xml", $"<workbook xmlns=\"{main}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>{names}</sheets></workbook>");
            var links = string.Concat(sheets.Select((_, i) => $"<Relationship Id=\"r{i + 1}\" Target=\"worksheets/sheet{i + 1}.xml\"/>"));
            Add("xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">{links}</Relationships>");

            for (var i = 0; i < sheets.Length; i++)
            {
                var cells = string.Concat(sheets[i].Cells.Select(cell => Xml(cell.Key, cell.Value)));
                Add($"xl/worksheets/sheet{i + 1}.xml", $"<worksheet xmlns=\"{main}\"><sheetData><row>{cells}</row></sheetData></worksheet>");
            }
        }

        return stream.ToArray();
    }

    private static string Xml(string reference, string value)
    {
        if (value.StartsWith('='))
        {
            var parts = value[1..].Split('|');
            return $"<c r=\"{reference}\"><f>{SecurityElement.Escape(parts[0])}</f><v>{parts[1]}</v></c>";
        }

        return decimal.TryParse(value, out _)
            ? $"<c r=\"{reference}\"><v>{value}</v></c>"
            : $"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(value)}</t></is></c>";
    }
}
