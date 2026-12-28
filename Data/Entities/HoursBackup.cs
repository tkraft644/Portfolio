using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Portfolio.Data.Entities;

public class HoursBackup
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public string Json { get; set; } = default!;

    public DateTime CreatedAtUtc { get; set; }
}

public class HoursBackupConfiguration : IEntityTypeConfiguration<HoursBackup>
{
    public void Configure(EntityTypeBuilder<HoursBackup> builder)
    {
        builder.ToTable("HoursBackups");
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Json).IsRequired();
        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
