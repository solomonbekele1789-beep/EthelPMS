using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Administration.Domain.Entities;

public class OfficeSupplyItem : AuditableEntity
{
    public string Sku { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string UnitOfMeasure { get; private set; } = "Unit";
    public decimal QuantityOnHand { get; private set; }
    public decimal ReorderLevel { get; private set; }
    public Guid? FacilityId { get; private set; }
    public Guid OrganizationId { get; set; }

    public bool NeedsReorder => QuantityOnHand <= ReorderLevel;

    private OfficeSupplyItem() { }

    public static OfficeSupplyItem Create(
        string sku,
        string name,
        string category,
        string unitOfMeasure,
        decimal quantityOnHand,
        decimal reorderLevel,
        Guid organizationId,
        Guid? facilityId = null)
    {
        if (quantityOnHand < 0)
            throw new ArgumentOutOfRangeException(nameof(quantityOnHand));
        if (reorderLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(reorderLevel));

        return new OfficeSupplyItem
        {
            Sku = sku.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Category = category.Trim(),
            UnitOfMeasure = unitOfMeasure.Trim(),
            QuantityOnHand = quantityOnHand,
            ReorderLevel = reorderLevel,
            FacilityId = facilityId,
            OrganizationId = organizationId
        };
    }

    public void Issue(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (quantity > QuantityOnHand)
            throw new InvalidOperationException("Insufficient supply quantity on hand.");
        QuantityOnHand -= quantity;
    }

    public void Restock(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        QuantityOnHand += quantity;
    }
}
