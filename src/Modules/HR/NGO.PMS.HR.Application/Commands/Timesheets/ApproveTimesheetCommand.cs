using FluentValidation;
using MediatR;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.HR.Application.Commands.Timesheets;

public record ApproveTimesheetCommand(Guid Id) : IRequest;

public class ApproveTimesheetCommandValidator : AbstractValidator<ApproveTimesheetCommand>
{
    public ApproveTimesheetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public class ApproveTimesheetCommandHandler : IRequestHandler<ApproveTimesheetCommand>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ApproveTimesheetCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ApproveTimesheetCommand request, CancellationToken cancellationToken)
    {
        var timesheet = await _db.Timesheets.FindAsync(new object[] { request.Id }, cancellationToken);

        if (timesheet == null)
            throw new NotFoundException("Timesheet", request.Id);

        timesheet.Approve(_currentUser.UserId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
