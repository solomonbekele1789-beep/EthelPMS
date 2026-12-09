using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.PlatformAdmin.Domain.Entities;

public class SubscriptionPackage : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public string? Code { get; private set; }
    public string? Description { get; private set; }
    public string? BadgeText { get; private set; }
    public int SortOrder { get; private set; }
    public int MaxUsers { get; private set; }
    public int MaxProjects { get; private set; }
    public int MaxStorageMb { get; private set; } = 2048;
    public int ApiRequestsPerMinute { get; private set; } = 300;
    public string[] IncludedModules { get; private set; } = [];
    public decimal PriceMonthlyUsd { get; private set; }
    public decimal PriceAnnualUsd { get; private set; }
    public decimal PriceMonthlyEtb { get; private set; }
    public decimal PriceAnnualEtb { get; private set; }
    public bool IsPublic { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public bool IsArchived { get; private set; }

    public static SubscriptionPackage Create(
        string name,
        int maxUsers,
        int maxProjects,
        string[] modules,
        decimal price,
        string? code = null,
        string? description = null,
        string? badgeText = null,
        int sortOrder = 0,
        decimal priceAnnualUsd = 0,
        decimal priceMonthlyEtb = 0,
        decimal priceAnnualEtb = 0,
        int maxStorageMb = 2048,
        int apiRequestsPerMinute = 300,
        bool isPublic = true)
    {
        var normalizedCode = string.IsNullOrWhiteSpace(code)
            ? name.Trim().ToLowerInvariant().Replace(' ', '-')
            : code.Trim().ToLowerInvariant();

        return new SubscriptionPackage
        {
            Name = name.Trim(),
            Code = normalizedCode,
            Description = description?.Trim(),
            BadgeText = badgeText?.Trim(),
            SortOrder = sortOrder,
            MaxUsers = maxUsers,
            MaxProjects = maxProjects,
            MaxStorageMb = maxStorageMb > 0 ? maxStorageMb : 2048,
            ApiRequestsPerMinute = apiRequestsPerMinute > 0 ? apiRequestsPerMinute : 300,
            IncludedModules = modules,
            PriceMonthlyUsd = price,
            PriceAnnualUsd = priceAnnualUsd,
            PriceMonthlyEtb = priceMonthlyEtb,
            PriceAnnualEtb = priceAnnualEtb,
            IsPublic = isPublic,
            IsActive = true,
            IsArchived = false
        };
    }

    public void Update(
        string name,
        int maxUsers,
        int maxProjects,
        string[] modules,
        decimal price,
        string? code = null,
        string? description = null,
        string? badgeText = null,
        int? sortOrder = null,
        decimal? priceAnnualUsd = null,
        decimal? priceMonthlyEtb = null,
        decimal? priceAnnualEtb = null,
        int? maxStorageMb = null,
        int? apiRequestsPerMinute = null,
        bool? isPublic = null)
    {
        Name = name.Trim();
        if (!string.IsNullOrWhiteSpace(code)) Code = code.Trim().ToLowerInvariant();
        if (description is not null) Description = description.Trim();
        if (badgeText is not null) BadgeText = string.IsNullOrWhiteSpace(badgeText) ? null : badgeText.Trim();
        if (sortOrder.HasValue) SortOrder = sortOrder.Value;
        MaxUsers = maxUsers;
        MaxProjects = maxProjects;
        if (maxStorageMb.HasValue && maxStorageMb.Value > 0) MaxStorageMb = maxStorageMb.Value;
        if (apiRequestsPerMinute.HasValue && apiRequestsPerMinute.Value > 0) ApiRequestsPerMinute = apiRequestsPerMinute.Value;
        IncludedModules = modules;
        PriceMonthlyUsd = price;
        if (priceAnnualUsd.HasValue) PriceAnnualUsd = priceAnnualUsd.Value;
        if (priceMonthlyEtb.HasValue) PriceMonthlyEtb = priceMonthlyEtb.Value;
        if (priceAnnualEtb.HasValue) PriceAnnualEtb = priceAnnualEtb.Value;
        if (isPublic.HasValue) IsPublic = isPublic.Value;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void Archive() { IsArchived = true; IsActive = false; }
    public void Unarchive() { IsArchived = false; IsActive = true; }
}
