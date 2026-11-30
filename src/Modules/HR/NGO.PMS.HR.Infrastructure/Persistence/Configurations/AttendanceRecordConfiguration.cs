using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.HR.Domain.Entities;

namespace NGO.PMS.HR.Infrastructure.Persistence.Configurations;

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_records");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.WorkedHours)
            .HasPrecision(10, 2);

        builder.Property(x => x.OvertimeHours)
            .HasPrecision(10, 2);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.EmployeeId, x.WorkDate })
            .IsUnique();

        builder.HasIndex(x => x.WorkDate);
        builder.HasIndex(x => x.Status);
    }
}
