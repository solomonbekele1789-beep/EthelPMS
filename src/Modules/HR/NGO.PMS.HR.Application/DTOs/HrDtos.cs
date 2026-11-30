using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.Application.DTOs;

public sealed record DepartmentDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentDepartmentId,
    Guid? OfficeId,
    Guid? HeadEmployeeId,
    string? Description,
    bool IsActive);

public sealed record PositionDto(
    Guid Id,
    string Code,
    string Title,
    Guid DepartmentId,
    string DepartmentName,
    string? GradeLevel,
    decimal? MinSalary,
    decimal? MaxSalary,
    string CurrencyCode,
    bool IsActive);

public sealed record EmployeeDto(
    Guid Id,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    Guid DepartmentId,
    string DepartmentName,
    Guid PositionId,
    string PositionTitle,
    EmploymentType EmploymentType,
    EmploymentStatus Status,
    DateTime HireDate,
    DateTime? TerminationDate);

public sealed record EmploymentContractDto(
    Guid Id,
    string ContractNumber,
    Guid EmployeeId,
    string EmployeeName,
    Guid? ProjectId,
    Guid? FundCodeId,
    DateTime StartDate,
    DateTime? EndDate,
    decimal GrossSalary,
    string CurrencyCode,
    decimal FtePercentage,
    ContractStatus Status);

public sealed record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    LeaveType LeaveType,
    DateTime StartDate,
    DateTime EndDate,
    decimal TotalDays,
    string? Reason,
    LeaveRequestStatus Status);

public sealed record HrSummaryDto(
    int ActiveEmployees,
    int ActiveDepartments,
    int ActiveContracts,
    int ContractsExpiringIn30Days,
    int PendingLeaveRequests);
