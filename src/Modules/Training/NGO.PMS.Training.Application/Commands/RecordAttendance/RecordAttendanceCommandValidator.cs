using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.RecordAttendance;

public sealed class RecordAttendanceCommandValidator : AbstractValidator<RecordAttendanceCommand>
{
    public RecordAttendanceCommandValidator()
    {
        RuleFor(x => x.TrainingParticipantId).NotEmpty();
    }
}
