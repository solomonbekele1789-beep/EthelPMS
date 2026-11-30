using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Domain.Entities;

public enum TransferStatus
{
    InTransit = 1,
    Received = 2,
    Cancelled = 3
}

public class StockTransfer : AuditableEntity, ISoftDeletable
{
    public string TransferNumber { get; private set; } = string.Empty;
    public Guid FromWarehouseId { get; private set; }
    public Guid ToWarehouseId { get; private set; }
    public Guid StockItemId { get; private set; }
    public string? BatchNumber { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTime TransferDate { get; private set; }
    public TransferStatus Status { get; private set; }
    public Guid? ReceivedBy { get; private set; }
    public DateTime? ReceivedAt { get; private set; }
    public Guid OrganizationId { get; private set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    private StockTransfer() { }

    public static StockTransfer Create(
        string transferNumber,
        Guid fromWarehouseId,
        Guid toWarehouseId,
        Guid stockItemId,
        decimal quantity,
        DateTime transferDate,
        Guid organizationId,
        string? batchNumber = null)
    {
        if (fromWarehouseId == toWarehouseId)
            throw new InvalidOperationException("Cannot transfer to the same warehouse.");

        return new StockTransfer
        {
            Id = Guid.NewGuid(),
            TransferNumber = transferNumber,
            FromWarehouseId = fromWarehouseId,
            ToWarehouseId = toWarehouseId,
            StockItemId = stockItemId,
            BatchNumber = batchNumber,
            Quantity = quantity,
            TransferDate = transferDate,
            Status = TransferStatus.InTransit,
            OrganizationId = organizationId
        };
    }

    public void ConfirmReceipt(Guid receivedByUserId)
    {
        if (Status != TransferStatus.InTransit)
            throw new InvalidOperationException("Only in-transit transfers can be received.");

        Status = TransferStatus.Received;
        ReceivedBy = receivedByUserId;
        ReceivedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status == TransferStatus.Received)
            throw new InvalidOperationException("Cannot cancel received transfers.");

        Status = TransferStatus.Cancelled;
    }
}
