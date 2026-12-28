using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Portfolio.Data.Entities;

public class PaymentsDocument
{
    public const int SingleId = 1;

    public int Id { get; set; }

    public string Json { get; set; } = default!;

    public int Revision { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

public class PaymentsDocumentConfiguration : IEntityTypeConfiguration<PaymentsDocument>
{
    public void Configure(EntityTypeBuilder<PaymentsDocument> builder)
    {
        builder.ToTable("PaymentsDocuments");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Json).IsRequired();
        builder.Property(x => x.Revision).IsConcurrencyToken();
    }
}
