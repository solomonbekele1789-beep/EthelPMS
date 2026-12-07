using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.RecordMeasurement;

public sealed class RecordMeasurementCommandValidator : AbstractValidator<RecordMeasurementCommand>
{
    public RecordMeasurementCommandValidator()
    {
        RuleFor(x => x.MealIndicatorId).NotEmpty();
        RuleFor(x => x.Period).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Value).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MeasurementDate).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x.Male).GreaterThanOrEqualTo(0).When(x => x.Male.HasValue);
        RuleFor(x => x.Female).GreaterThanOrEqualTo(0).When(x => x.Female.HasValue);
    }
}
