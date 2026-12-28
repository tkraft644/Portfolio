using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Portfolio.Payments;

public enum PaymentStatus
{
    Open,
    Paid,
    Company,
}

public sealed class Income
{
    [StringLength(100)]
    public string? Name { get; set; }

    [Range(0, 100000000)]
    public decimal Amount { get; set; }

    [Range(0, 1000)]
    public decimal? Hours { get; set; }

    [Range(0, 100000)]
    public decimal? Rate { get; set; }

    public bool Taxed { get; set; }

    public bool FromHours { get; set; }

    public bool Manual { get; set; }
}

public sealed class PaymentItem
{
    [StringLength(100)]
    public string? Name { get; set; }

    [Range(0, 100000000)]
    public decimal Amount { get; set; }

    [Range(0, 100)]
    public decimal? Percent { get; set; }

    [StringLength(60)]
    public string? Account { get; set; }

    public bool OutsideBudget { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<PaymentStatus>))]
    public PaymentStatus Status { get; set; }
}

public sealed class PaymentMonth
{
    public const int MaxIncomes = 20;
    public const int MaxItems = 100;

    [Range(2000, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }

    [MaxLength(MaxIncomes)]
    public List<Income> Incomes { get; set; } = [];

    [MaxLength(MaxItems)]
    public List<PaymentItem> Fixed { get; set; } = [];

    [MaxLength(MaxItems)]
    public List<PaymentItem> Variable { get; set; } = [];

    [Range(-100000000, 100000000)]
    public decimal? SavingsStart { get; set; }

    public decimal Norm { get; set; }

    [JsonIgnore]
    public bool IsComplete => Incomes?.All(income => income is not null) == true
        && Fixed?.All(item => item is not null && Enum.IsDefined(item.Status)) == true
        && Variable?.All(item => item is not null && Enum.IsDefined(item.Status)) == true;
}

public sealed class PaymentsData
{
    public List<PaymentMonth> Months { get; set; } = [];

    public void Put(PaymentMonth month)
    {
        Remove(month.Year, month.Month);
        Months.Add(month);
        Months = Months.OrderBy(item => item.Year).ThenBy(item => item.Month).ToList();
    }

    public bool Remove(int year, int month) => Months.RemoveAll(item => item.Year == year && item.Month == month) > 0;
}

public sealed record PaymentsView(int Revision, IReadOnlyList<PaymentMonth> Months);

public sealed record RevisionView(int Revision);

public sealed record MonthSaved(int Revision, decimal Norm);

public sealed class MonthUpdate
{
    public int Revision { get; set; }

    [Required]
    public PaymentMonth Month { get; set; } = default!;
}

public sealed class PaymentsRevision
{
    public int Revision { get; set; }
}
