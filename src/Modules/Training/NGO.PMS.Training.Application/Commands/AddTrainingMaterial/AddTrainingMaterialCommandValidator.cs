using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.AddTrainingMaterial;

public sealed class AddTrainingMaterialCommandValidator : AbstractValidator<AddTrainingMaterialCommand>
{
    public AddTrainingMaterialCommandValidator()
    {
        RuleFor(x => x.TrainingProgramId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.MaterialType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.FileUrl).MaximumLength(2000);
    }
}
