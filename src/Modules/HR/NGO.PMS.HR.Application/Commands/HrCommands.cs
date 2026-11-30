using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Domain.Entities;
using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Application.Commands;

public sealed record CreateDepartmentCommand(
    string Code,
    string Name,
    Guid? ParentDepartmentId = null,
    Guid? OfficeId = null,
    string? Description = null) : IRequest<Guid>;

public sealed class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
    }
}

public sealed class CreateDepartmentCommandHandler : IRequestHandler<CreateDepartmentCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateDepartmentCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var dept = Department.Create(
            request.Code, request.Name, _currentUser.OrganizationId,
            request.ParentDepartmentId, request.OfficeId, request.Description);
        _db.Departments.Add(dept);
        await _db.SaveChangesAsync(cancellationToken);
        return dept.Id;
    }
}

public sealed record CreatePositionCommand(
    string Code,
    string Title,
    Guid DepartmentId,
    string? GradeLevel = null,
    decimal? MinSalary = null,
    decimal? MaxSalary = null,
    string CurrencyCode = "ETB") : IRequest<Guid>;

public sealed class CreatePositionCommandValidator : AbstractValidator<CreatePositionCommand>
{
    public CreatePositionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.DepartmentId).NotEmpty();
    }
}

public sealed class CreatePositionCommandHandler : IRequestHandler<CreatePositionCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreatePositionCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreatePositionCommand request, CancellationToken cancellationToken)
    {
        var pos = Position.Create(
            request.Code, request.Title, request.DepartmentId, _currentUser.OrganizationId,
            request.GradeLevel, request.MinSalary, request.MaxSalary, request.CurrencyCode);
        _db.Positions.Add(pos);
        await _db.SaveChangesAsync(cancellationToken);
        return pos.Id;
    }
}

public sealed record CreateEmployeeCommand(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId,
    Guid PositionId,
    EmploymentType EmploymentType,
    DateTime HireDate,
    string? Phone = null,
    Guid? OfficeId = null,
    string? NationalIdOrTin = null) : IRequest<Guid>;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.PositionId).NotEmpty();
    }
}

public sealed class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateEmployeeCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var emp = Employee.Create(
            request.EmployeeNumber, request.FirstName, request.LastName, request.Email,
            request.DepartmentId, request.PositionId, request.EmploymentType, request.HireDate,
            _currentUser.OrganizationId, request.Phone, request.OfficeId, null, null, request.NationalIdOrTin);
        _db.Employees.Add(emp);
        await _db.SaveChangesAsync(cancellationToken);
        return emp.Id;
    }
}

public sealed record TerminateEmployeeCommand(Guid EmployeeId, DateTime TerminationDate) : IRequest;

public sealed class TerminateEmployeeCommandHandler : IRequestHandler<TerminateEmployeeCommand>
{
    private readonly IHrDbContext _db;
    public TerminateEmployeeCommandHandler(IHrDbContext db) => _db = db;

    public async Task Handle(TerminateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var emp = await _db.Employees.FirstOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Employee {request.EmployeeId} not found.");
        emp.Terminate(request.TerminationDate);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateEmploymentContractCommand(
    string ContractNumber,
    Guid EmployeeId,
    DateTime StartDate,
    decimal GrossSalary,
    string CurrencyCode,
    decimal FtePercentage,
    DateTime? EndDate = null,
    Guid? ProjectId = null,
    Guid? FundCodeId = null) : IRequest<Guid>;

public sealed class CreateEmploymentContractCommandValidator : AbstractValidator<CreateEmploymentContractCommand>
{
    public CreateEmploymentContractCommandValidator()
    {
        RuleFor(x => x.ContractNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.GrossSalary).GreaterThan(0);
        RuleFor(x => x.FtePercentage).InclusiveBetween(1, 100);
    }
}

public sealed class CreateEmploymentContractCommandHandler : IRequestHandler<CreateEmploymentContractCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateEmploymentContractCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateEmploymentContractCommand request, CancellationToken cancellationToken)
    {
        var contract = EmploymentContract.Create(
            request.ContractNumber, request.EmployeeId, request.StartDate, request.GrossSalary,
            request.CurrencyCode, request.FtePercentage, _currentUser.OrganizationId,
            request.EndDate, request.ProjectId, request.FundCodeId);
        _db.EmploymentContracts.Add(contract);
        await _db.SaveChangesAsync(cancellationToken);
        return contract.Id;
    }
}

public sealed record ActivateContractCommand(Guid ContractId) : IRequest;

public sealed class ActivateContractCommandHandler : IRequestHandler<ActivateContractCommand>
{
    private readonly IHrDbContext _db;
    public ActivateContractCommandHandler(IHrDbContext db) => _db = db;

    public async Task Handle(ActivateContractCommand request, CancellationToken cancellationToken)
    {
        var contract = await _db.EmploymentContracts.FirstOrDefaultAsync(x => x.Id == request.ContractId, cancellationToken)
            ?? throw new KeyNotFoundException($"Contract {request.ContractId} not found.");
        contract.Activate();
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record SubmitLeaveRequestCommand(
    Guid EmployeeId,
    LeaveType LeaveType,
    DateTime StartDate,
    DateTime EndDate,
    string? Reason = null) : IRequest<Guid>;

public sealed class SubmitLeaveRequestCommandValidator : AbstractValidator<SubmitLeaveRequestCommand>
{
    public SubmitLeaveRequestCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}

public sealed class SubmitLeaveRequestCommandHandler : IRequestHandler<SubmitLeaveRequestCommand, Guid>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public SubmitLeaveRequestCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(SubmitLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leave = LeaveRequest.Create(
            request.EmployeeId, request.LeaveType, request.StartDate, request.EndDate,
            _currentUser.OrganizationId, request.Reason);
        _db.LeaveRequests.Add(leave);
        await _db.SaveChangesAsync(cancellationToken);
        return leave.Id;
    }
}

public sealed record ApproveLeaveRequestCommand(Guid LeaveRequestId) : IRequest;

public sealed class ApproveLeaveRequestCommandHandler : IRequestHandler<ApproveLeaveRequestCommand>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ApproveLeaveRequestCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ApproveLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leave = await _db.LeaveRequests.FirstOrDefaultAsync(x => x.Id == request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request {request.LeaveRequestId} not found.");
        leave.Approve(_currentUser.UserId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record RejectLeaveRequestCommand(Guid LeaveRequestId, string? Reason = null) : IRequest;

public sealed class RejectLeaveRequestCommandHandler : IRequestHandler<RejectLeaveRequestCommand>
{
    private readonly IHrDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RejectLeaveRequestCommandHandler(IHrDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(RejectLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leave = await _db.LeaveRequests.FirstOrDefaultAsync(x => x.Id == request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request {request.LeaveRequestId} not found.");
        leave.Reject(_currentUser.UserId, request.Reason);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
