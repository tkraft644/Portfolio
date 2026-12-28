using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Portfolio.Data.Entities;

public class PaymentsBackup
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public string Json { get; set; } = default!;

    public DateTime CreatedAtUtc { get; set; }
}

public class PaymentsBackupConfiguration : IEntityTypeConfiguration<PaymentsBackup>
{
    public void Configure(EntityTypeBuilder<PaymentsBackup> builder)
    {
        builder.ToTable("PaymentsBackups");
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Json).IsRequired();
        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
