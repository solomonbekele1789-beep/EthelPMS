using FluentValidation;
using MediatR;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Application.Commands.StockBatches.CreateStockBatch;

public record CreateStockBatchCommand(
    Guid StockItemId,
    Guid WarehouseId,
    string BatchNumber,
    decimal QuantityAvailable,
    decimal UnitCost,
    string CurrencyCode,
    DateTime ReceivedDate,
    DateTime? ExpiryDate = null) : IRequest<Guid>;

public class CreateStockBatchCommandValidator : AbstractValidator<CreateStockBatchCommand>
{
    public CreateStockBatchCommandValidator()
    {
        RuleFor(x => x.StockItemId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.BatchNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.QuantityAvailable).GreaterThan(0);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.ReceivedDate).NotEmpty();
    }
}

public class CreateStockBatchCommandHandler : IRequestHandler<CreateStockBatchCommand, Guid>
{
    private readonly IAssetsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateStockBatchCommandHandler(IAssetsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateStockBatchCommand request, CancellationToken cancellationToken)
    {
        var batch = StockBatch.Create(
            request.StockItemId,
            request.WarehouseId,
            request.BatchNumber,
            request.QuantityAvailable,
            request.UnitCost,
            request.CurrencyCode,
            request.ReceivedDate,
            _currentUser.OrganizationId,
            request.ExpiryDate);

        _db.StockBatches.Add(batch);
        await _db.SaveChangesAsync(cancellationToken);
        return batch.Id;
    }
}
