using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Domain.Entities;

public enum RequisitionStatus
{
    Submitted = 1,
    Approved = 2,
    Issued = 3,
    Rejected = 4
}

public class StockRequisition : AuditableEntity, ISoftDeletable
{
    public string RequisitionNumber { get; private set; } = string.Empty;
    public Guid WarehouseId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public RequisitionStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public Guid OrganizationId { get; private set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public List<StockRequisitionLine> Lines { get; private set; } = new();

    private StockRequisition() { }

    public static StockRequisition Create(
        string requisitionNumber,
        Guid warehouseId,
        Guid requestedByUserId,
        Guid organizationId,
        Guid? projectId = null)
    {
        return new StockRequisition
        {
            Id = Guid.NewGuid(),
            RequisitionNumber = requisitionNumber,
            WarehouseId = warehouseId,
            RequestedByUserId = requestedByUserId,
            ProjectId = projectId,
            Status = RequisitionStatus.Submitted,
            OrganizationId = organizationId
        };
    }

    public void AddLine(StockRequisitionLine line)
    {
        Lines.Add(line);
    }

    public void Approve(Guid approverId)
    {
        if (Status != RequisitionStatus.Submitted)
            throw new InvalidOperationException("Only submitted requisitions can be approved.");

        Status = RequisitionStatus.Approved;
        ApprovedBy = approverId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Issue()
    {
        if (Status != RequisitionStatus.Approved)
            throw new InvalidOperationException("Only approved requisitions can be issued.");

        Status = RequisitionStatus.Issued;
    }

    public void Reject()
    {
        if (Status != RequisitionStatus.Submitted)
            throw new InvalidOperationException("Only submitted requisitions can be rejected.");

        Status = RequisitionStatus.Rejected;
    }
}

public class StockRequisitionLine : BaseEntity
{
    public Guid StockRequisitionId { get; private set; }
    public Guid StockItemId { get; private set; }
    public decimal RequestedQty { get; private set; }
    public decimal IssuedQty { get; private set; }

    private StockRequisitionLine() { }

    public static StockRequisitionLine Create(
        Guid stockRequisitionId,
        Guid stockItemId,
        decimal requestedQty)
    {
        return new StockRequisitionLine
        {
            Id = Guid.NewGuid(),
            StockRequisitionId = stockRequisitionId,
            StockItemId = stockItemId,
            RequestedQty = requestedQty,
            IssuedQty = 0
        };
    }

    public void RecordIssuance(decimal quantity)
    {
        if (quantity > RequestedQty)
            throw new InvalidOperationException("Cannot issue more than requested quantity.");

        IssuedQty = quantity;
    }
}
