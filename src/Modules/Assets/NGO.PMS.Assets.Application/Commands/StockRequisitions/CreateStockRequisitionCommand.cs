using FluentValidation;
using MediatR;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Application.Commands.StockRequisitions.CreateStockRequisition;

public record StockRequisitionLineRequest(Guid StockItemId, decimal RequestedQty);

public record CreateStockRequisitionCommand(
    string RequisitionNumber,
    Guid WarehouseId,
    List<StockRequisitionLineRequest> Lines,
    Guid? ProjectId = null) : IRequest<Guid>;

public class CreateStockRequisitionCommandValidator : AbstractValidator<CreateStockRequisitionCommand>
{
    public CreateStockRequisitionCommandValidator()
    {
        RuleFor(x => x.RequisitionNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.StockItemId).NotEmpty();
            line.RuleFor(l => l.RequestedQty).GreaterThan(0);
        });
    }
}

public class CreateStockRequisitionCommandHandler : IRequestHandler<CreateStockRequisitionCommand, Guid>
{
    private readonly IAssetsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateStockRequisitionCommandHandler(IAssetsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateStockRequisitionCommand request, CancellationToken cancellationToken)
    {
        var requisition = StockRequisition.Create(
            request.RequisitionNumber,
            request.WarehouseId,
            _currentUser.UserId,
            _currentUser.OrganizationId,
            request.ProjectId);

        foreach (var lineRequest in request.Lines)
        {
            var line = StockRequisitionLine.Create(
                requisition.Id,
                lineRequest.StockItemId,
                lineRequest.RequestedQty);
            requisition.AddLine(line);
        }

        _db.StockRequisitions.Add(requisition);
        await _db.SaveChangesAsync(cancellationToken);
        return requisition.Id;
    }
}
