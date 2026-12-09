using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.PlatformAdmin.Domain.Events;

namespace NGO.PMS.PlatformAdmin.Domain.Entities;

public class PlatformTenant : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string AdminEmail { get; private set; } = string.Empty;
    public string? LogoUrl { get; private set; }
    public string? PrimaryColor { get; private set; }
    public string Status { get; private set; } = TenantStatus.Pending;
    public Guid SubscriptionPackageId { get; private set; }
    public DateTimeOffset? ActivatedAt { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }
    public string? SuspensionReason { get; private set; }
    public int MaxUsers { get; private set; } = 10;
    public int MaxProjects { get; private set; } = 5;
    public int MaxStorageMb { get; private set; } = 2048;
    public int ApiRequestsPerMinute { get; private set; } = 300;
    public DateTimeOffset? PausedAt { get; private set; }
    public string? PauseReason { get; private set; }
    public DateTimeOffset? DecommissionedAt { get; private set; }
    public string? DecommissionReason { get; private set; }
    public string Timezone { get; private set; } = "Africa/Addis_Ababa";
    public string? ConnectionString { get; private set; }

    // Onboarding & Trial Governance
    public string OrganizationType { get; private set; } = "LocalNGO";
    public string CountryCode { get; private set; } = "ETH";
    public string DefaultCurrency { get; private set; } = "ETB";
    public short CalendarPreference { get; private set; }
    public string HeadOfficeName { get; private set; } = "Head Office";
    public string? AdminFirstName { get; private set; }
    public string? AdminLastName { get; private set; }
    public string? AdminPhone { get; private set; }
    public string? AdminJobTitle { get; private set; }
    public string? PendingPasswordHash { get; private set; }
    public DateTimeOffset? TrialStartedAt { get; private set; }
    public DateTimeOffset? TrialEndsAt { get; private set; }
    public int TrialExtendedCount { get; private set; }
    public string TrialLockMode { get; private set; } = "ReadOnly";
    public DateTimeOffset? TrialWarned7dAt { get; private set; }
    public DateTimeOffset? TrialWarned2dAt { get; private set; }
    public DateTimeOffset? TrialExpiredEmailAt { get; private set; }

    // Navigation
    public SubscriptionPackage SubscriptionPackage { get; private set; } = null!;
    public ICollection<TenantModule> TenantModules { get; private set; } = [];
    public ICollection<TenantAccessKey> AccessKeys { get; private set; } = [];

    public static PlatformTenant Create(string name, string slug, string adminEmail, Guid packageId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Slug required.", nameof(slug));

        var tenant = new PlatformTenant
        {
            Name = name.Trim(),
            Slug = slug.ToLowerInvariant().Trim(),
            AdminEmail = adminEmail.ToLowerInvariant().Trim(),
            SubscriptionPackageId = packageId,
            Status = TenantStatus.Pending
        };
        tenant.AddDomainEvent(new TenantCreatedEvent(tenant.Id, tenant.Name, tenant.AdminEmail));
        return tenant;
    }

    public static PlatformTenant CreateSelfRegistered(
        string name,
        string slug,
        string organizationType,
        string countryCode,
        string defaultCurrency,
        short calendarPreference,
        string timezone,
        string headOfficeName,
        string adminFirstName,
        string adminLastName,
        string adminEmail,
        string? adminPhone,
        string? adminJobTitle,
        string passwordHash,
        Guid defaultPackageId,
        int trialMaxUsers,
        int trialMaxProjects,
        string defaultLockMode)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Slug required.", nameof(slug));
        if (string.IsNullOrWhiteSpace(adminEmail)) throw new ArgumentException("Admin email required.", nameof(adminEmail));

        var tenant = new PlatformTenant
        {
            Name = name.Trim(),
            Slug = slug.ToLowerInvariant().Trim(),
            OrganizationType = string.IsNullOrWhiteSpace(organizationType) ? "LocalNGO" : organizationType.Trim(),
            CountryCode = string.IsNullOrWhiteSpace(countryCode) ? "ETH" : countryCode.Trim().ToUpperInvariant(),
            DefaultCurrency = string.IsNullOrWhiteSpace(defaultCurrency) ? "ETB" : defaultCurrency.Trim().ToUpperInvariant(),
            CalendarPreference = calendarPreference,
            Timezone = string.IsNullOrWhiteSpace(timezone) ? "Africa/Addis_Ababa" : timezone.Trim(),
            HeadOfficeName = string.IsNullOrWhiteSpace(headOfficeName) ? "Head Office" : headOfficeName.Trim(),
            AdminFirstName = adminFirstName.Trim(),
            AdminLastName = adminLastName.Trim(),
            AdminEmail = adminEmail.ToLowerInvariant().Trim(),
            AdminPhone = adminPhone?.Trim(),
            AdminJobTitle = adminJobTitle?.Trim(),
            PendingPasswordHash = passwordHash,
            SubscriptionPackageId = defaultPackageId,
            MaxUsers = trialMaxUsers,
            MaxProjects = trialMaxProjects,
            TrialLockMode = string.IsNullOrWhiteSpace(defaultLockMode) ? "ReadOnly" : defaultLockMode,
            Status = TenantStatus.PendingActivation
        };
        tenant.AddDomainEvent(new TenantCreatedEvent(tenant.Id, tenant.Name, tenant.AdminEmail));
        return tenant;
    }

    public void StartProvisioning()
    {
        Status = TenantStatus.Provisioning;
    }

    public void Activate()
    {
        Status = TenantStatus.Active;
        ActivatedAt = DateTimeOffset.UtcNow;
        AddDomainEvent(new TenantActivatedEvent(Id, Name));
    }

    public void StartTrial(int trialDays, string lockMode)
    {
        var now = DateTimeOffset.UtcNow;
        Status = TenantStatus.Trial;
        ActivatedAt = now;
        TrialStartedAt = now;
        TrialEndsAt = now.AddDays(Math.Max(1, trialDays));
        TrialLockMode = string.Equals(lockMode, "Suspended", StringComparison.OrdinalIgnoreCase)
            ? "Suspended"
            : "ReadOnly";
        AddDomainEvent(new TenantActivatedEvent(Id, Name));
    }

    public void ExtendTrial(int additionalDays)
    {
        if (additionalDays <= 0) throw new ArgumentOutOfRangeException(nameof(additionalDays));
        var baseDate = TrialEndsAt.HasValue && TrialEndsAt.Value > DateTimeOffset.UtcNow
            ? TrialEndsAt.Value
            : DateTimeOffset.UtcNow;
        TrialEndsAt = baseDate.AddDays(additionalDays);
        TrialExtendedCount++;
        if (Status == TenantStatus.TrialExpired)
            Status = TenantStatus.Trial;
    }

    public void ConvertTrialToActive(Guid packageId, int maxUsers, int maxProjects)
    {
        SubscriptionPackageId = packageId;
        MaxUsers = maxUsers;
        MaxProjects = maxProjects;
        Status = TenantStatus.Active;
        SuspendedAt = null;
        SuspensionReason = null;
    }

    public void MarkTrialExpired()
    {
        Status = TenantStatus.TrialExpired;
    }

    public void SetTrialLockMode(string lockMode)
    {
        TrialLockMode = string.Equals(lockMode, "Suspended", StringComparison.OrdinalIgnoreCase)
            ? "Suspended"
            : "ReadOnly";
    }

    public void ClearPendingPasswordHash() => PendingPasswordHash = null;
    public void MarkTrialWarned7d() => TrialWarned7dAt = DateTimeOffset.UtcNow;
    public void MarkTrialWarned2d() => TrialWarned2dAt = DateTimeOffset.UtcNow;
    public void MarkTrialExpiredEmailSent() => TrialExpiredEmailAt = DateTimeOffset.UtcNow;

    public void Suspend(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        Status = TenantStatus.Suspended;
        SuspendedAt = DateTimeOffset.UtcNow;
        SuspensionReason = reason;
        AddDomainEvent(new TenantSuspendedEvent(Id, Name, reason));
    }

    public void Approve()
    {
        Status = TenantStatus.Active;
        ActivatedAt ??= DateTimeOffset.UtcNow;
        SuspendedAt = null;
        SuspensionReason = null;
        PausedAt = null;
        PauseReason = null;
        AddDomainEvent(new TenantActivatedEvent(Id, Name));
    }

    public void Pause(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        Status = TenantStatus.Paused;
        PausedAt = DateTimeOffset.UtcNow;
        PauseReason = reason.Trim();
    }

    public void Decommission(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        Status = TenantStatus.Decommissioned;
        DecommissionedAt = DateTimeOffset.UtcNow;
        DecommissionReason = reason.Trim();
    }

    public void UpdateQuotas(int maxUsers, int maxProjects, int maxStorageMb, int apiRequestsPerMinute)
    {
        if (maxUsers <= 0) throw new ArgumentOutOfRangeException(nameof(maxUsers));
        if (maxProjects <= 0) throw new ArgumentOutOfRangeException(nameof(maxProjects));
        if (maxStorageMb <= 0) throw new ArgumentOutOfRangeException(nameof(maxStorageMb));
        if (apiRequestsPerMinute <= 0) throw new ArgumentOutOfRangeException(nameof(apiRequestsPerMinute));
        MaxUsers = maxUsers;
        MaxProjects = maxProjects;
        MaxStorageMb = maxStorageMb;
        ApiRequestsPerMinute = apiRequestsPerMinute;
    }

    public void Reactivate()
    {
        Status = TenantStatus.Active;
        SuspendedAt = null;
        SuspensionReason = null;
        PausedAt = null;
        PauseReason = null;
    }

    public void Update(string? name, int? maxUsers, int? maxProjects, string? timezone)
    {
        if (name is not null) Name = name.Trim();
        if (maxUsers.HasValue) MaxUsers = maxUsers.Value;
        if (maxProjects.HasValue) MaxProjects = maxProjects.Value;
        if (timezone is not null) Timezone = timezone;
    }

    public void UpdateBranding(string? logoUrl, string? primaryColor)
    {
        LogoUrl = logoUrl;
        PrimaryColor = primaryColor;
    }

    public void ChangeSubscription(Guid packageId, int maxUsers, int maxProjects)
    {
        SubscriptionPackageId = packageId;
        MaxUsers = maxUsers;
        MaxProjects = maxProjects;
    }
}
