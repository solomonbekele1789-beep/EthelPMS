using FluentValidation;
using MediatR;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.HR.Application.Commands.Timesheets;

public record SubmitTimesheetCommand(Guid Id) : IRequest;

public class SubmitTimesheetCommandValidator : AbstractValidator<SubmitTimesheetCommand>
{
    public SubmitTimesheetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public class SubmitTimesheetCommandHandler : IRequestHandler<SubmitTimesheetCommand>
{
    private readonly IHrDbContext _db;

    public SubmitTimesheetCommandHandler(IHrDbContext db)
    {
        _db = db;
    }

    public async Task Handle(SubmitTimesheetCommand request, CancellationToken cancellationToken)
    {
        var timesheet = await _db.Timesheets.FindAsync(new object[] { request.Id }, cancellationToken);

        if (timesheet == null)
            throw new NotFoundException("Timesheet", request.Id);

        timesheet.Submit();
        await _db.SaveChangesAsync(cancellationToken);
    }
}
