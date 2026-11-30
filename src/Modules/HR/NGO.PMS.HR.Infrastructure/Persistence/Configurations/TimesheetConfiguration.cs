using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.HR.Domain.Entities;

namespace NGO.PMS.HR.Infrastructure.Persistence.Configurations;

public class TimesheetConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        builder.ToTable("timesheets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TotalHoursWorked)
            .HasPrecision(10, 2);

        builder.Property(x => x.RejectionReason)
            .HasMaxLength(500);

        builder.HasMany(x => x.Entries)
            .WithOne()
            .HasForeignKey(x => x.TimesheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.EmployeeId, x.PeriodYear, x.PeriodMonth });
        builder.HasIndex(x => x.Status);
    }
}

public class TimesheetEntryConfiguration : IEntityTypeConfiguration<TimesheetEntry>
{
    public void Configure(EntityTypeBuilder<TimesheetEntry> builder)
    {
        builder.ToTable("timesheet_entries");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Hours)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.HasIndex(x => x.TimesheetId);
        builder.HasIndex(x => x.WorkDate);
        builder.HasIndex(x => x.ProjectId);
    }
}
