using FluentValidation;
using MediatR;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Application.Commands.StockTransfers.CreateStockTransfer;

public record CreateStockTransferCommand(
    string TransferNumber,
    Guid FromWarehouseId,
    Guid ToWarehouseId,
    Guid StockItemId,
    decimal Quantity,
    DateTime TransferDate,
    string? BatchNumber = null) : IRequest<Guid>;

public class CreateStockTransferCommandValidator : AbstractValidator<CreateStockTransferCommand>
{
    public CreateStockTransferCommandValidator()
    {
        RuleFor(x => x.TransferNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.FromWarehouseId).NotEmpty();
        RuleFor(x => x.ToWarehouseId).NotEmpty()
            .NotEqual(x => x.FromWarehouseId).WithMessage("Source and destination warehouse must differ.");
        RuleFor(x => x.StockItemId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.TransferDate).NotEmpty();
    }
}

public class CreateStockTransferCommandHandler : IRequestHandler<CreateStockTransferCommand, Guid>
{
    private readonly IAssetsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateStockTransferCommandHandler(IAssetsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateStockTransferCommand request, CancellationToken cancellationToken)
    {
        var transfer = StockTransfer.Create(
            request.TransferNumber,
            request.FromWarehouseId,
            request.ToWarehouseId,
            request.StockItemId,
            request.Quantity,
            request.TransferDate,
            _currentUser.OrganizationId,
            request.BatchNumber);

        _db.StockTransfers.Add(transfer);
        await _db.SaveChangesAsync(cancellationToken);
        return transfer.Id;
    }
}
