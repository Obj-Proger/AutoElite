using AutoElite.Infrastructure.AccessLog;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="AccessLogRecord"/>. The log is read the latest first, by member of staff and by student, and removed
/// by age, so each of those has an index. The records keep the identifiers without foreign keys: the log outlives what
/// it names.
/// </summary>
internal sealed class AccessLogRecordConfiguration : IEntityTypeConfiguration<AccessLogRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AccessLogRecord> builder)
    {
        builder.ToTable("access_log");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Id).ValueGeneratedNever();
        builder.Property(record => record.Action).HasConversion<string>().HasMaxLength(AutoEliteDbContext.EnumMaxLength);
        builder.Property(record => record.Details).HasMaxLength(AccessLogRecord.MaxDetailsLength);
        builder.Property(record => record.Address).HasMaxLength(AccessLogRecord.MaxAddressLength);
        builder.Property(record => record.DeviceName).HasMaxLength(AccessLogRecord.MaxDeviceNameLength);
        builder.HasIndex(record => record.AtUtc);
        builder.HasIndex(record => new { record.UserId, record.AtUtc });
        builder.HasIndex(record => new { record.SubjectUserId, record.AtUtc });
    }
}
