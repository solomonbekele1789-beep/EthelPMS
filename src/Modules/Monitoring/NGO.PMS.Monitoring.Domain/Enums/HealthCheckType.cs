namespace NGO.PMS.Monitoring.Domain.Enums;

public enum HealthCheckType
{
    Database = 1,
    Api = 2,
    Worker = 3,
    Infrastructure = 4,
    External = 5
}
