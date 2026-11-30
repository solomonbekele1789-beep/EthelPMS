using FluentValidation;
using MediatR;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using AutoMapper;

namespace NGO.PMS.HR.Application.Commands.Timesheets;

public record CreateTimesheetCommand(
    Guid EmployeeId,
    int PeriodYear,
    int PeriodMonth,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    List<TimesheetEntryDto> Entries) : IRequest<Guid>;

public class CreateTimesheetCommandValidator : AbstractValidator<CreateTimesheetCommand>
{
    public CreateTimesheetCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.PeriodYear).GreaterThan(2000).LessThanOrEqualTo(2100);
        RuleFor(x => x.PeriodMonth).GreaterThan(0).LessThanOrEqualTo(12);
        RuleFor(x => x.PeriodStart).NotEmpty();
        RuleFor(x => x.PeriodEnd).GreaterThanOrEqualTo(x => x.PeriodStart);
        RuleFor(x => x.Entries).NotEmpty();
    }
}

public class CreateTimesheetCommandHandler : IRequestHandler<CreateTimesheetCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateTimesheetCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateTimesheetCommand request, CancellationToken cancellationToken)
    {
        var timesheet = Timesheet.Create(
            request.EmployeeId,
            request.PeriodYear,
            request.PeriodMonth,
            request.PeriodStart,
            request.PeriodEnd,
            _currentUser.OrganizationId);

        foreach (var entryDto in request.Entries)
        {
            var entry = TimesheetEntry.Create(
                timesheet.Id,
                entryDto.WorkDate,
                entryDto.Hours,
                entryDto.ProjectId,
                entryDto.FundCodeId,
                entryDto.ActivityId,
                entryDto.IsLeaveHours,
                entryDto.Notes);

            timesheet.AddEntry(entry);
        }

        _db.Timesheets.Add(timesheet);
        await _db.SaveChangesAsync(cancellationToken);

        return timesheet.Id;
    }
}
