using FluentValidation;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;

public class CreateSubscriptionPackageCommandValidator : AbstractValidator<CreateSubscriptionPackageCommand>
{
    public CreateSubscriptionPackageCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
        RuleFor(x => x.MaxProjects).GreaterThan(0);
        RuleFor(x => x.IncludedModules).NotNull();
        RuleFor(x => x.PriceMonthlyUsd).GreaterThanOrEqualTo(0);
    }
}
