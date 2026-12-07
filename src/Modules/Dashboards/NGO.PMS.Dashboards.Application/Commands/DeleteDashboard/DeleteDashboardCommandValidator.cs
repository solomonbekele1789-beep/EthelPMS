using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.DeleteDashboard;

public sealed class DeleteDashboardCommandValidator : AbstractValidator<DeleteDashboardCommand>
{
    public DeleteDashboardCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
