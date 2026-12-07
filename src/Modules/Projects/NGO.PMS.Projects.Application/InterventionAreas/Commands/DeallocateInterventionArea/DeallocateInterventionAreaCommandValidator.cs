using FluentValidation;

namespace NGO.PMS.Projects.Application.InterventionAreas.Commands.DeallocateInterventionArea;

public sealed class DeallocateInterventionAreaCommandValidator : AbstractValidator<DeallocateInterventionAreaCommand>
{
    public DeallocateInterventionAreaCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.AllocationId).NotEmpty();
    }
}
