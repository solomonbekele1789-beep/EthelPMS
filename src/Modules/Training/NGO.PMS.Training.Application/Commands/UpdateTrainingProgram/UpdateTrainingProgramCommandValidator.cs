using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.UpdateTrainingProgram;

public sealed class UpdateTrainingProgramCommandValidator : AbstractValidator<UpdateTrainingProgramCommand>
{
    public UpdateTrainingProgramCommandValidator()
    {
        RuleFor(x => x.ProgramId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.TotalSessions).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}
