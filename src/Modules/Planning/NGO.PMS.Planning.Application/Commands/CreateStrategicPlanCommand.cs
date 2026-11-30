using FluentValidation;
using MediatR;
using NGO.PMS.Planning.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Planning.Application.Commands;

public record CreateStrategicPlanCommand(
    string Title,
    int StartYear,
    int EndYear,
    string? Vision = null,
    string? Mission = null) : IRequest<Guid>;

public class CreateStrategicPlanCommandValidator : AbstractValidator<CreateStrategicPlanCommand>
{
    public CreateStrategicPlanCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StartYear).GreaterThan(2000).LessThanOrEqualTo(2100);
        RuleFor(x => x.EndYear).GreaterThan(x => x.StartYear);
    }
}

public class CreateStrategicPlanCommandHandler : IRequestHandler<CreateStrategicPlanCommand, Guid>
{
    private readonly IPlanningDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateStrategicPlanCommandHandler(IPlanningDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateStrategicPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = StrategicPlan.Create(
            request.Title,
            request.StartYear,
            request.EndYear,
            _currentUser.OrganizationId,
            request.Vision,
            request.Mission);

        _db.StrategicPlans.Add(plan);
        await _db.SaveChangesAsync(cancellationToken);

        return plan.Id;
    }
}
