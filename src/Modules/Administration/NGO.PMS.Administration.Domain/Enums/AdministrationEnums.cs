namespace NGO.PMS.Administration.Domain.Enums;

public enum FacilityType
{
    HeadOffice = 1,
    RegionalOffice = 2,
    FieldOffice = 3,
    Warehouse = 4,
    TrainingCenter = 5,
    GuestHouse = 6
}

public enum AdminRequestCategory
{
    VehicleBooking = 1,
    FacilityMaintenance = 2,
    OfficeSupplies = 3,
    ItSupport = 4,
    SecurityAndAccess = 5,
    Other = 6
}

public enum AdminRequestPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}

public enum AdminRequestStatus
{
    Submitted = 1,
    Approved = 2,
    InProgress = 3,
    Completed = 4,
    Rejected = 5
}
