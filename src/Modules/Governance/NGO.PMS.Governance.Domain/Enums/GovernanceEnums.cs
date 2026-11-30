namespace NGO.PMS.Governance.Domain.Enums;

public enum BoardMemberRole
{
    Chairperson = 1,
    ViceChairperson = 2,
    Secretary = 3,
    Treasurer = 4,
    Member = 5,
    ExecutiveDirectorExOfficio = 6
}

public enum MeetingType
{
    BoardMeeting = 1,
    AnnualGeneralAssembly = 2,
    ExtraordinaryGeneralAssembly = 3,
    CommitteeMeeting = 4,
    StaffMeeting = 5,
    PartnerCoordination = 6,
    DonorReview = 7,
    StakeholderWorkshop = 8
}

public enum MeetingStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum ResolutionStatus
{
    Proposed = 1,
    Passed = 2,
    Rejected = 3,
    Deferred = 4,
    Implemented = 5
}

public enum PolicyStatus
{
    Draft = 1,
    Active = 2,
    UnderReview = 3,
    Archived = 4
}

public enum ComplianceFilingType
{
    AcsoAnnualActivityReport = 1,
    AcsoAnnualFinancialReport = 2,
    AcsoLicenseRenewal = 3,
    TaxClearance = 4,
    ExternalAuditReport = 5,
    DonorComplianceFiling = 6,
    Other = 7
}

public enum ComplianceStatus
{
    Upcoming = 1,
    InProgress = 2,
    Submitted = 3,
    Approved = 4,
    Overdue = 5
}
