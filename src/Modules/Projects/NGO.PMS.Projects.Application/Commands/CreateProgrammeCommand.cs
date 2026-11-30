using FluentValidation;
using MediatR;
using NGO.PMS.Projects.Application;
using NGO.PMS.Projects.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Projects.Application.Commands;

public record CreateProgrammeCommand(
    string Code,
    string Name,
    string Sector,
    DateTime StartDate,
    decimal TotalBudgetTarget,
    string CurrencyCode,
    string? Description = null,
    DateTime? EndDate = null,
    Guid? ProgrammeManagerId = null) : IRequest<Guid>;

public class CreateProgrammeCommandValidator : AbstractValidator<CreateProgrammeCommand>
{
    public CreateProgrammeCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sector).NotEmpty().MaximumLength(100);
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.TotalBudgetTarget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
    }
}

public class CreateProgrammeCommandHandler : IRequestHandler<CreateProgrammeCommand, Guid>
{
    private readonly IProjectsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateProgrammeCommandHandler(IProjectsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateProgrammeCommand request, CancellationToken cancellationToken)
    {
        var programme = Programme.Create(
            request.Code,
            request.Name,
            request.Sector,
            request.StartDate,
            request.TotalBudgetTarget,
            request.CurrencyCode,
            _currentUser.OrganizationId,
            request.Description,
            request.EndDate,
            request.ProgrammeManagerId);

        _db.Programmes.Add(programme);
        await _db.SaveChangesAsync(cancellationToken);

        return programme.Id;
    }
}
