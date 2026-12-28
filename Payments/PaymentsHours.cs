using Portfolio.Hours;

namespace Portfolio.Payments;

public static class PaymentsHours
{
    public static void Apply(IEnumerable<PaymentMonth> months, Workbook workbook)
    {
        foreach (var month in months)
        {
            var worked = new DateOnly(month.Year, month.Month, 1).AddMonths(-1);
            month.Norm = Reports.Month(workbook, worked.Year, worked.Month).Target / 60m;
            foreach (var income in month.Incomes.Where(income => income.FromHours && income.Rate is not null))
            {
                income.Hours = month.Norm;
                if (!income.Manual)
                {
                    income.Amount = Math.Round(month.Norm * income.Rate!.Value, 2);
                }
            }
        }
    }

    public static void Link(IEnumerable<PaymentMonth> months, DateOnly today)
    {
        var current = months.Where(month => month.Year > today.Year || (month.Year == today.Year && month.Month >= today.Month));
        foreach (var income in current.SelectMany(month => month.Incomes))
        {
            income.FromHours = income.Taxed && income.Hours is not null && income.Rate is not null;
        }
    }
}
