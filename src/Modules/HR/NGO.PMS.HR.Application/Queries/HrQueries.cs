using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.Application.Queries;

public sealed record ListDepartmentsQuery() : IRequest<IReadOnlyList<DepartmentDto>>;

public sealed class ListDepartmentsQueryHandler : IRequestHandler<ListDepartmentsQuery, IReadOnlyList<DepartmentDto>>
{
    private readonly IHrDbContext _db;
    public ListDepartmentsQueryHandler(IHrDbContext db) => _db = db;

    public async Task<IReadOnlyList<DepartmentDto>> Handle(ListDepartmentsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Departments.AsNoTracking()
            .OrderBy(x => x.Code)
            .Select(x => new DepartmentDto(
                x.Id, x.Code, x.Name, x.ParentDepartmentId, x.OfficeId,
                x.HeadEmployeeId, x.Description, x.IsActive))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListPositionsQuery(Guid? DepartmentId = null) : IRequest<IReadOnlyList<PositionDto>>;

public sealed class ListPositionsQueryHandler : IRequestHandler<ListPositionsQuery, IReadOnlyList<PositionDto>>
{
    private readonly IHrDbContext _db;
    public ListPositionsQueryHandler(IHrDbContext db) => _db = db;

    public async Task<IReadOnlyList<PositionDto>> Handle(ListPositionsQuery request, CancellationToken cancellationToken)
    {
        var depts = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var q = _db.Positions.AsNoTracking().AsQueryable();
        if (request.DepartmentId.HasValue) q = q.Where(x => x.DepartmentId == request.DepartmentId.Value);

        var items = await q.OrderBy(x => x.Code).ToListAsync(cancellationToken);
        return items.Select(x => new PositionDto(
            x.Id, x.Code, x.Title, x.DepartmentId,
            depts.GetValueOrDefault(x.DepartmentId, string.Empty),
            x.GradeLevel, x.MinSalary, x.MaxSalary, x.CurrencyCode, x.IsActive)).ToList();
    }
}

public sealed record ListEmployeesQuery(Guid? DepartmentId = null, EmploymentStatus? Status = null) : IRequest<IReadOnlyList<EmployeeDto>>;

public sealed class ListEmployeesQueryHandler : IRequestHandler<ListEmployeesQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IHrDbContext _db;
    public ListEmployeesQueryHandler(IHrDbContext db) => _db = db;

    public async Task<IReadOnlyList<EmployeeDto>> Handle(ListEmployeesQuery request, CancellationToken cancellationToken)
    {
        var depts = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var positions = await _db.Positions.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Title, cancellationToken);

        var q = _db.Employees.AsNoTracking().AsQueryable();
        if (request.DepartmentId.HasValue) q = q.Where(x => x.DepartmentId == request.DepartmentId.Value);
        if (request.Status.HasValue) q = q.Where(x => x.Status == request.Status.Value);

        var items = await q.OrderBy(x => x.EmployeeNumber).ToListAsync(cancellationToken);
        return items.Select(x => new EmployeeDto(
            x.Id, x.EmployeeNumber, x.FirstName, x.LastName, x.Email, x.Phone,
            x.DepartmentId, depts.GetValueOrDefault(x.DepartmentId, string.Empty),
            x.PositionId, positions.GetValueOrDefault(x.PositionId, string.Empty),
            x.EmploymentType, x.Status, x.HireDate, x.TerminationDate)).ToList();
    }
}

public sealed record ListEmploymentContractsQuery(Guid? EmployeeId = null) : IRequest<IReadOnlyList<EmploymentContractDto>>;

public sealed class ListEmploymentContractsQueryHandler : IRequestHandler<ListEmploymentContractsQuery, IReadOnlyList<EmploymentContractDto>>
{
    private readonly IHrDbContext _db;
    public ListEmploymentContractsQueryHandler(IHrDbContext db) => _db = db;

    public async Task<IReadOnlyList<EmploymentContractDto>> Handle(ListEmploymentContractsQuery request, CancellationToken cancellationToken)
    {
        var emps = await _db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => $"{e.FirstName} {e.LastName}", cancellationToken);
        var q = _db.EmploymentContracts.AsNoTracking().AsQueryable();
        if (request.EmployeeId.HasValue) q = q.Where(x => x.EmployeeId == request.EmployeeId.Value);

        var items = await q.OrderByDescending(x => x.StartDate).ToListAsync(cancellationToken);
        return items.Select(x => new EmploymentContractDto(
            x.Id, x.ContractNumber, x.EmployeeId, emps.GetValueOrDefault(x.EmployeeId, string.Empty),
            x.ProjectId, x.FundCodeId, x.StartDate, x.EndDate,
            x.GrossSalary, x.CurrencyCode, x.FtePercentage, x.Status)).ToList();
    }
}

public sealed record ListLeaveRequestsQuery(LeaveRequestStatus? Status = null) : IRequest<IReadOnlyList<LeaveRequestDto>>;

public sealed class ListLeaveRequestsQueryHandler : IRequestHandler<ListLeaveRequestsQuery, IReadOnlyList<LeaveRequestDto>>
{
    private readonly IHrDbContext _db;
    public ListLeaveRequestsQueryHandler(IHrDbContext db) => _db = db;

    public async Task<IReadOnlyList<LeaveRequestDto>> Handle(ListLeaveRequestsQuery request, CancellationToken cancellationToken)
    {
        var emps = await _db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => $"{e.FirstName} {e.LastName}", cancellationToken);
        var q = _db.LeaveRequests.AsNoTracking().AsQueryable();
        if (request.Status.HasValue) q = q.Where(x => x.Status == request.Status.Value);

        var items = await q.OrderByDescending(x => x.StartDate).ToListAsync(cancellationToken);
        return items.Select(x => new LeaveRequestDto(
            x.Id, x.EmployeeId, emps.GetValueOrDefault(x.EmployeeId, string.Empty),
            x.LeaveType, x.StartDate, x.EndDate, x.TotalDays, x.Reason, x.Status)).ToList();
    }
}

public sealed record GetHrSummaryQuery() : IRequest<HrSummaryDto>;

public sealed class GetHrSummaryQueryHandler : IRequestHandler<GetHrSummaryQuery, HrSummaryDto>
{
    private readonly IHrDbContext _db;
    public GetHrSummaryQueryHandler(IHrDbContext db) => _db = db;

    public async Task<HrSummaryDto> Handle(GetHrSummaryQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow.Date;
        var in30Days = now.AddDays(30);

        var activeEmployees = await _db.Employees.AsNoTracking().CountAsync(x => x.Status == EmploymentStatus.Active, cancellationToken);
        var activeDepts = await _db.Departments.AsNoTracking().CountAsync(x => x.IsActive, cancellationToken);
        var activeContracts = await _db.EmploymentContracts.AsNoTracking().CountAsync(x => x.Status == ContractStatus.Active, cancellationToken);
        var expiring = await _db.EmploymentContracts.AsNoTracking().CountAsync(
            x => x.Status == ContractStatus.Active && x.EndDate.HasValue && x.EndDate.Value >= now && x.EndDate.Value <= in30Days,
            cancellationToken);
        var pendingLeave = await _db.LeaveRequests.AsNoTracking().CountAsync(x => x.Status == LeaveRequestStatus.Pending, cancellationToken);

        return new HrSummaryDto(activeEmployees, activeDepts, activeContracts, expiring, pendingLeave);
    }
}
