using FluentValidation;
using MediatR;
using NGO.PMS.FieldOps.Application.Contracts;
using NGO.PMS.FieldOps.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FieldOps.Application.Commands;

public record CreateFieldVisitCommand(
    Guid ProjectId,
    Guid LeadUserId,
    DateTime PlannedDate,
    string CommunityOrSiteName,
    string Purpose,
    Guid? InterventionAreaId = null,
    Guid? OfficeId = null,
    decimal? Latitude = null,
    decimal? Longitude = null) : IRequest<Guid>;

public class CreateFieldVisitCommandValidator : AbstractValidator<CreateFieldVisitCommand>
{
    public CreateFieldVisitCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.LeadUserId).NotEmpty();
        RuleFor(x => x.PlannedDate).NotEmpty();
        RuleFor(x => x.CommunityOrSiteName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Purpose).NotEmpty().MaximumLength(1000);
    }
}

public class CreateFieldVisitCommandHandler : IRequestHandler<CreateFieldVisitCommand, Guid>
{
    private readonly IFieldOpsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateFieldVisitCommandHandler(IFieldOpsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateFieldVisitCommand request, CancellationToken cancellationToken)
    {
        var visitNumber = $"FV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        var visit = FieldVisit.Create(
            visitNumber,
            request.ProjectId,
            request.LeadUserId,
            request.PlannedDate,
            request.CommunityOrSiteName,
            request.Purpose,
            _currentUser.OrganizationId,
            request.InterventionAreaId,
            request.OfficeId,
            request.Latitude,
            request.Longitude);

        _db.FieldVisits.Add(visit);
        await _db.SaveChangesAsync(cancellationToken);

        return visit.Id;
    }
}
