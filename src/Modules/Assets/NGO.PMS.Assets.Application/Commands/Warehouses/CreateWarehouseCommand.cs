using FluentValidation;
using MediatR;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Application.Commands.Warehouses.CreateWarehouse;

public record CreateWarehouseCommand(
    string Code,
    string Name,
    string? LocationAddress = null,
    Guid? OfficeId = null,
    Guid? ManagerUserId = null) : IRequest<Guid>;

public class CreateWarehouseCommandValidator : AbstractValidator<CreateWarehouseCommand>
{
    public CreateWarehouseCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public class CreateWarehouseCommandHandler : IRequestHandler<CreateWarehouseCommand, Guid>
{
    private readonly IAssetsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateWarehouseCommandHandler(IAssetsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = Warehouse.Create(
            request.Code,
            request.Name,
            _currentUser.OrganizationId,
            request.LocationAddress,
            request.OfficeId,
            request.ManagerUserId);

        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync(cancellationToken);
        return warehouse.Id;
    }
}
