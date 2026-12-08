namespace NGO.PMS.Monitoring.Domain.Enums;

public enum SystemEventCategory
{
    Exception = 1,
    HttpError = 2,
    DbError = 3,
    AuthFailure = 4,
    JobFailure = 5,
    SlowQuery = 6,
    HealthDegradation = 7,
    ThresholdBreach = 8
}
