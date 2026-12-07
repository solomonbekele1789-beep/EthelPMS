using FluentValidation;

namespace NGO.PMS.Participants.Application.Graduation.Commands.UpdateBenchmark;

public sealed class UpdateBenchmarkCommandValidator : AbstractValidator<UpdateBenchmarkCommand>
{
    public UpdateBenchmarkCommandValidator()
    {
        RuleFor(x => x.BenchmarkId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Domain).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ThresholdP2).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ThresholdP3).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ThresholdP4).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Weight).InclusiveBetween(0, 1);
    }
}
