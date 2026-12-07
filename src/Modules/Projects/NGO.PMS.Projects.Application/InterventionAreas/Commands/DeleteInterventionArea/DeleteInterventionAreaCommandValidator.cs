using FluentValidation;

namespace NGO.PMS.Projects.Application.InterventionAreas.Commands.DeleteInterventionArea;

public sealed class DeleteInterventionAreaCommandValidator : AbstractValidator<DeleteInterventionAreaCommand>
{
    public DeleteInterventionAreaCommandValidator()
    {
        RuleFor(x => x.InterventionAreaId).NotEmpty();
    }
}
