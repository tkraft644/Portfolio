using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Portfolio.Data.Entities;

public class VisitEvent
{
    public long Id { get; set; }

    public Guid ViewId { get; set; }

    public Guid VisitId { get; set; }

    public string Kind { get; set; } = default!;

    public string Path { get; set; } = default!;

    public int Seconds { get; set; }

    public string? Referrer { get; set; }

    public string Device { get; set; } = default!;

    public string Language { get; set; } = default!;

    public DateTime CreatedAtUtc { get; set; }
}

public class VisitEventConfiguration : IEntityTypeConfiguration<VisitEvent>
{
    public void Configure(EntityTypeBuilder<VisitEvent> builder)
    {
        builder.ToTable("VisitEvents");
        builder.Property(x => x.Kind).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Path).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Referrer).HasMaxLength(200);
        builder.Property(x => x.Device).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Language).HasMaxLength(8).IsRequired();
        builder.HasIndex(x => x.ViewId).IsUnique();
        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
