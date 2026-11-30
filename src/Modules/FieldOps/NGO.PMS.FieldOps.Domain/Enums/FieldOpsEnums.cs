namespace NGO.PMS.FieldOps.Domain.Enums;

public enum FieldVisitStatus
{
    Planned = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum FieldReportStatus
{
    Draft = 1,
    Submitted = 2,
    Reviewed = 3
}

public enum SyncStatus
{
    Pending = 1,
    Applied = 2,
    Conflict = 3,
    Failed = 4
}

public enum EntityType
{
    Participant = 1,
    MealMeasurement = 2,
    FieldReport = 3,
    FieldVisit = 4,
    AttendanceRecord = 5
}
