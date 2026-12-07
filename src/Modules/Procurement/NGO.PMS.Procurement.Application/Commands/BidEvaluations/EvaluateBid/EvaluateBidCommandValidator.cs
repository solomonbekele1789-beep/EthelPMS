using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.BidEvaluations.EvaluateBid;

public sealed class EvaluateBidCommandValidator : AbstractValidator<EvaluateBidCommand>
{
    public EvaluateBidCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.RfqResponseId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();

        RuleFor(x => x.TechnicalScore)
            .InclusiveBetween(0, 100);

        RuleFor(x => x.FinancialScore)
            .InclusiveBetween(0, 100);

        RuleFor(x => x.TechnicalWeight)
            .InclusiveBetween(0, 100);

        RuleFor(x => x.FinancialWeight)
            .InclusiveBetween(0, 100);

        RuleFor(x => x).Must(x => x.TechnicalWeight + x.FinancialWeight == 100)
            .WithName("Weights")
            .WithMessage("TechnicalWeight and FinancialWeight must sum to 100.");

        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
