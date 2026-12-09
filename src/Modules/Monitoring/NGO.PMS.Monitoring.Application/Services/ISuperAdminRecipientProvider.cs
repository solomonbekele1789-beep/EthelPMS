namespace NGO.PMS.Monitoring.Application.Services;

public interface ISuperAdminRecipientProvider
{
    Task<IReadOnlyList<Guid>> GetSuperAdminUserIdsAsync(CancellationToken ct);
}
