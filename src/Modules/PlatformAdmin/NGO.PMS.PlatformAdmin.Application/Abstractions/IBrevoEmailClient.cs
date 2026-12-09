namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

public interface IBrevoEmailClient
{
    Task<string?> SendActivationKeyEmailAsync(
        string toEmail,
        string adminName,
        string organizationName,
        string activationKey,
        string activationUrl,
        int ttlMinutes,
        CancellationToken ct = default);

    Task SendWorkspaceReadyEmailAsync(
        string toEmail,
        string adminName,
        string organizationName,
        string slug,
        DateTimeOffset trialEndsAt,
        IReadOnlyList<string> enabledModules,
        CancellationToken ct = default);

    Task SendTrialLifecycleEmailAsync(
        string toEmail,
        string organizationName,
        int daysRemaining,
        string lockMode,
        CancellationToken ct = default);
}
