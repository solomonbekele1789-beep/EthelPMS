using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Domain.Entities;

public class StockBatch : AuditableEntity, ISoftDeletable
{
    public Guid StockItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public string BatchNumber { get; private set; } = string.Empty;
    public DateTime? ExpiryDate { get; private set; }
    public decimal QuantityAvailable { get; private set; }
    public decimal UnitCost { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public DateTime ReceivedDate { get; private set; }
    public Guid OrganizationId { get; private set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    private StockBatch() { }

    public static StockBatch Create(
        Guid stockItemId,
        Guid warehouseId,
        string batchNumber,
        decimal quantityAvailable,
        decimal unitCost,
        string currencyCode,
        DateTime receivedDate,
        Guid organizationId,
        DateTime? expiryDate = null)
    {
        return new StockBatch
        {
            Id = Guid.NewGuid(),
            StockItemId = stockItemId,
            WarehouseId = warehouseId,
            BatchNumber = batchNumber,
            ExpiryDate = expiryDate,
            QuantityAvailable = quantityAvailable,
            UnitCost = unitCost,
            CurrencyCode = currencyCode,
            ReceivedDate = receivedDate,
            OrganizationId = organizationId
        };
    }

    public void AdjustQuantity(decimal adjustment)
    {
        QuantityAvailable += adjustment;

        if (QuantityAvailable < 0)
            throw new InvalidOperationException("Quantity cannot be negative.");
    }

    public bool IsExpiringSoon(int daysAhead = 30)
    {
        return ExpiryDate.HasValue &&
               ExpiryDate.Value >= DateTime.UtcNow &&
               (ExpiryDate.Value - DateTime.UtcNow).TotalDays <= daysAhead;
    }

    public bool IsExpired()
    {
        return ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;
    }
}
