using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Procurement;
using NGO.PMS.Procurement.Application.Abstractions;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseOrders.ApprovePurchaseOrder;

/// <summary>
/// Transitions an issued PO to Approved status and writes a
/// PurchaseOrderApprovedIntegrationEvent to the outbox so FundAccounting
/// can record the budget commitment.
/// </summary>
public sealed class ApprovePurchaseOrderCommandHandler : IRequestHandler<ApprovePurchaseOrderCommand>
{
    private readonly IProcurementDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ApprovePurchaseOrderCommandHandler(
        IProcurementDbContext db,
        ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ApprovePurchaseOrderCommand request, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders
            .Include(p => p.Items)
            .FirstOrDefaultAsync(
                p => p.Id == request.PurchaseOrderId
                  && p.OrganizationId == _currentUser.OrganizationId, ct)
            ?? throw new NotFoundException("PurchaseOrder", request.PurchaseOrderId);

        po.Approve(
            _currentUser.UserId,
            request.ProjectId,
            request.BudgetLineId,
            request.CurrencyCode);

        var integrationEvent = new PurchaseOrderApprovedIntegrationEvent
        {
            PurchaseOrderId = po.Id,
            ProjectId       = po.ProjectId,
            BudgetLineId    = po.BudgetLineId,
            TotalAmount     = po.TotalAmount,
            Currency        = po.CurrencyCode,
            ApprovedAt      = po.ApprovedAt ?? DateTimeOffset.UtcNow,
            TenantId        = po.TenantId,
            OrganizationId  = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
        await _db.SaveChangesAsync(ct);
    }
}
