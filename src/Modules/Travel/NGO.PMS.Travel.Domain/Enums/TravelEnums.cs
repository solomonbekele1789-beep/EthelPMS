namespace NGO.PMS.Travel.Domain.Enums;

public enum TravelType
{
    DomesticField = 1,
    DomesticRegional = 2,
    International = 3
}

public enum TravelRequestStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    AdvanceIssued = 4,
    Completed = 5,
    Settled = 6,
    Rejected = 7,
    Cancelled = 8
}

public enum TransportMode
{
    OrganizationVehicle = 1,
    DomesticFlight = 2,
    InternationalFlight = 3,
    PublicTransport = 4,
    Rental = 5
}

public enum SettlementStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    ReimbursedOrRefunded = 4
}
