using System.Text;
using System.Text.Json;
using Portfolio.Hours;
using Xunit;

namespace Portfolio.Tests;

public sealed class HoursCoreTests
{
    [Theory]
    [InlineData("8", 480)]
    [InlineData("7:30", 450)]
    [InlineData("7,5", 450)]
    [InlineData("0.25", 15)]
    [InlineData("8h", 480)]
    public void ParsesDurations(string text, int expected)
    {
        Assert.True(Formats.TryParseDuration(text, out var minutes));
        Assert.Equal(expected, minutes);
    }

    [Fact]
    public void RateAppliesFromChosenMonth()
    {
        var workbook = new Workbook(new HoursData());
        workbook.Data.Rates.Add(new RateChange { Year = 2026, Month = 1, Rate = 50 });
        workbook.Data.Rates.Add(new RateChange { Year = 2026, Month = 7, Rate = 80 });
        workbook.Day(new DateOnly(2026, 6, 1)).Minutes = 60;
        workbook.Day(new DateOnly(2026, 7, 1)).Minutes = 60;

        Assert.Equal(50, Reports.Month(workbook, 2026, 6).Net);
        Assert.Equal(80, Reports.Month(workbook, 2026, 7).Net);
        Assert.Equal(80, Reports.RateFor(workbook.Data, 2027, 1));
        Assert.Equal(50, Reports.RateFor(workbook.Data, 2025, 1));
    }

    [Fact]
    public void ProjectChipsFillTheDay()
    {
        var workbook = new Workbook(new HoursData());
        var day = workbook.Day(new DateOnly(2026, 3, 2));

        workbook.AddProjectTime(day, "A", "x");
        Assert.Equal(480, day.TotalMinutes());

        day.Projects[0].Minutes = 180;
        workbook.AddProjectTime(day, "B", "y");

        Assert.Equal(300, day.Projects[1].Minutes);
        Assert.False(day.IsMissingProject());
    }

    [Fact]
    public void RemovingLastProjectKeepsHours()
    {
        var workbook = new Workbook(new HoursData());
        var day = workbook.Day(new DateOnly(2026, 3, 2));
        workbook.SetWholeDay(day, "A", "x");

        workbook.RemoveProject(day, day.Projects[0]);

        Assert.Equal(480, day.Minutes);
        Assert.True(day.IsMissingProject());
    }

    [Fact]
    public void TimeOffReducesBank()
    {
        var workbook = new Workbook(new HoursData());
        workbook.Day(new DateOnly(2026, 3, 2)).Minutes = 600;
        workbook.SetKind(workbook.Day(new DateOnly(2026, 3, 3)), DayKind.TimeOff);

        var stats = Reports.Month(workbook, 2026, 3);

        Assert.Equal(120, stats.Deviation);
        Assert.Equal(-360, stats.Bank);
    }

    [Fact]
    public void ExportsExcelAndMultiPagePdf()
    {
        var workbook = new Workbook(new HoursData());
        for (var day = 1; day <= 31; day++)
        {
            workbook.SetWholeDay(workbook.Day(new DateOnly(2026, 3, day)), $"Klient {day}", "Projekt");
        }

        var excel = Export.Excel(workbook, 2026, 3);
        var pdf = Export.Pdf(workbook, 2026, 3);

        Assert.Equal("PK", Encoding.ASCII.GetString(excel, 0, 2));
        Assert.Contains("/Count 2", Encoding.ASCII.GetString(pdf));
    }

    [Theory]
    [InlineData("""{"HourlyRateText":"70","Days":[]}""")]
    [InlineData("""{"Version":2}""")]
    [InlineData("""{"Version":2,"Days":[{"Date":"2026-03-02","Projects":null}]}""")]
    [InlineData("""[]""")]
    public void RejectsFilesThatAreNotAppData(string json) =>
        Assert.Throws<JsonException>(() => HoursStore.ParseImport(json));
}
