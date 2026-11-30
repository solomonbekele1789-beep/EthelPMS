namespace NGO.PMS.HR.Domain.Enums;

public enum EmploymentType
{
    FullTime = 1,
    PartTime = 2,
    FixedTermProject = 3,
    Consultant = 4,
    Intern = 5,
    Volunteer = 6
}

public enum EmploymentStatus
{
    Active = 1,
    OnProbation = 2,
    OnLeave = 3,
    Suspended = 4,
    Terminated = 5,
    Resigned = 6
}

public enum ContractStatus
{
    Draft = 1,
    Active = 2,
    Expired = 3,
    Renewed = 4,
    Terminated = 5
}

public enum LeaveType
{
    Annual = 1,
    Sick = 2,
    Maternity = 3,
    Paternity = 4,
    Compassionate = 5,
    Unpaid = 6,
    Study = 7
}

public enum LeaveRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
