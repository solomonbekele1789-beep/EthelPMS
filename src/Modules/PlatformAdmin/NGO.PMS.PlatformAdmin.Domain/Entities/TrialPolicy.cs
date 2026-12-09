using NGO.PMS.PlatformAdmin.Domain.Constants;

namespace NGO.PMS.PlatformAdmin.Domain.Entities;

public sealed class TrialPolicy
{
    public static readonly Guid SingletonId = Guid.Parse("a0000000-0000-4000-8000-000000000001");

    public Guid Id { get; private set; } = SingletonId;
    public bool SelfRegistrationEnabled { get; private set; } = true;
    public bool RequireSuperAdminReview { get; private set; }
    public int DefaultTrialDays { get; private set; } = 30;
    public int TrialMaxUsers { get; private set; } = 25;
    public int TrialMaxProjects { get; private set; } = 15;
    public int TrialMaxStorageMb { get; private set; } = 2048;
    public int ActivationKeyTtlMinutes { get; private set; } = 15;
    public string DefaultLockMode { get; private set; } = "ReadOnly";
    public string[] AllowedTrialModules { get; private set; } = [.. PlatformModules.All];
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public string? UpdatedBy { get; private set; }

    private TrialPolicy() { }

    public static TrialPolicy CreateDefault() => new();

    public void Update(
        bool selfRegistrationEnabled,
        bool requireSuperAdminReview,
        int defaultTrialDays,
        int trialMaxUsers,
        int trialMaxProjects,
        int trialMaxStorageMb,
        int activationKeyTtlMinutes,
        string defaultLockMode,
        string[] allowedTrialModules,
        string updatedBy)
    {
        SelfRegistrationEnabled = selfRegistrationEnabled;
        RequireSuperAdminReview = requireSuperAdminReview;
        DefaultTrialDays = Math.Clamp(defaultTrialDays, 1, 365);
        TrialMaxUsers = Math.Clamp(trialMaxUsers, 1, 10_000);
        TrialMaxProjects = Math.Clamp(trialMaxProjects, 1, 10_000);
        TrialMaxStorageMb = Math.Clamp(trialMaxStorageMb, 100, 1_000_000);
        ActivationKeyTtlMinutes = Math.Clamp(activationKeyTtlMinutes, 5, 1440);
        DefaultLockMode = string.Equals(defaultLockMode, "Suspended", StringComparison.OrdinalIgnoreCase)
            ? "Suspended"
            : "ReadOnly";
        AllowedTrialModules = allowedTrialModules.Length > 0 ? allowedTrialModules : [.. PlatformModules.All];
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy;
    }
}
