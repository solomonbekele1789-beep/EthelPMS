using FluentValidation;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;

public class UpdateSubscriptionPackageCommandValidator : AbstractValidator<UpdateSubscriptionPackageCommand>
{
    public UpdateSubscriptionPackageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
        RuleFor(x => x.MaxProjects).GreaterThan(0);
        RuleFor(x => x.IncludedModules).NotNull();
        RuleFor(x => x.PriceMonthlyUsd).GreaterThanOrEqualTo(0);
    }
}
