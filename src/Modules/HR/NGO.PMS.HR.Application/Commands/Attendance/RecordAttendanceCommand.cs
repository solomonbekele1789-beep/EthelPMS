using FluentValidation;
using MediatR;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Domain.Entities;
using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Application.Commands.Attendance;

public record RecordAttendanceCommand(
    Guid EmployeeId,
    DateTime WorkDate,
    AttendanceStatus Status,
    TimeSpan? CheckInTime = null,
    TimeSpan? CheckOutTime = null,
    Guid? OfficeId = null,
    string? Notes = null) : IRequest<Guid>;

public class RecordAttendanceCommandValidator : AbstractValidator<RecordAttendanceCommand>
{
    public RecordAttendanceCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.WorkDate).NotEmpty();
    }
}

public class RecordAttendanceCommandHandler : IRequestHandler<RecordAttendanceCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RecordAttendanceCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(RecordAttendanceCommand request, CancellationToken cancellationToken)
    {
        var record = AttendanceRecord.Create(
            request.EmployeeId,
            request.WorkDate,
            request.Status,
            _currentUser.OrganizationId,
            request.CheckInTime,
            request.CheckOutTime,
            request.OfficeId,
            request.Notes);

        _db.AttendanceRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}
