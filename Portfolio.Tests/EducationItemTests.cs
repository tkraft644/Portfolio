using Portfolio.Models;
using Xunit;

namespace Portfolio.Tests;

public sealed class EducationItemTests
{
    [Theory]
    [InlineData(2018, 2020, "2018 – 2020")]
    [InlineData(2020, 2020, "2020")]
    public void Period_ShowsYearsOnly(int from, int to, string expected)
    {
        var item = new EducationItem { School = "Szkoła", From = new DateTime(from, 2, 1), To = new DateTime(to, 9, 30) };

        Assert.Equal(expected, item.PeriodText);
    }
}
