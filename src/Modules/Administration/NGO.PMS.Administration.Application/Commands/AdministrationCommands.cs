using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Administration.Application.Abstractions;
using NGO.PMS.Administration.Domain.Entities;
using NGO.PMS.Administration.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Administration.Application.Commands;

public sealed record CreateOfficeFacilityCommand(
    string Code,
    string Name,
    FacilityType FacilityType,
    string Address,
    int Capacity,
    decimal? MonthlyLeaseCost = null,
    string CurrencyCode = "ETB",
    DateTime? LeaseEndDate = null,
    Guid? OfficeId = null) : IRequest<Guid>;

public sealed class CreateOfficeFacilityCommandValidator : AbstractValidator<CreateOfficeFacilityCommand>
{
    public CreateOfficeFacilityCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
    }
}

public sealed class CreateOfficeFacilityCommandHandler : IRequestHandler<CreateOfficeFacilityCommand, Guid>
{
    private readonly IAdministrationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateOfficeFacilityCommandHandler(IAdministrationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateOfficeFacilityCommand request, CancellationToken cancellationToken)
    {
        var facility = OfficeFacility.Create(
            request.Code, request.Name, request.FacilityType, request.Address, request.Capacity,
            _currentUser.OrganizationId, request.MonthlyLeaseCost, request.CurrencyCode,
            request.LeaseEndDate, request.OfficeId);
        _db.OfficeFacilities.Add(facility);
        await _db.SaveChangesAsync(cancellationToken);
        return facility.Id;
    }
}

public sealed record CreateSupplyItemCommand(
    string Sku,
    string Name,
    string Category,
    string UnitOfMeasure,
    decimal QuantityOnHand,
    decimal ReorderLevel,
    Guid? FacilityId = null) : IRequest<Guid>;

public sealed class CreateSupplyItemCommandValidator : AbstractValidator<CreateSupplyItemCommand>
{
    public CreateSupplyItemCommandValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.QuantityOnHand).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateSupplyItemCommandHandler : IRequestHandler<CreateSupplyItemCommand, Guid>
{
    private readonly IAdministrationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateSupplyItemCommandHandler(IAdministrationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateSupplyItemCommand request, CancellationToken cancellationToken)
    {
        var item = OfficeSupplyItem.Create(
            request.Sku, request.Name, request.Category, request.UnitOfMeasure,
            request.QuantityOnHand, request.ReorderLevel, _currentUser.OrganizationId, request.FacilityId);
        _db.OfficeSupplyItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        return item.Id;
    }
}

public sealed record AdjustSupplyStockCommand(Guid ItemId, decimal Quantity, bool IsIssue) : IRequest;

public sealed class AdjustSupplyStockCommandHandler : IRequestHandler<AdjustSupplyStockCommand>
{
    private readonly IAdministrationDbContext _db;
    public AdjustSupplyStockCommandHandler(IAdministrationDbContext db) => _db = db;

    public async Task Handle(AdjustSupplyStockCommand request, CancellationToken cancellationToken)
    {
        var item = await _db.OfficeSupplyItems.FirstOrDefaultAsync(x => x.Id == request.ItemId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supply item {request.ItemId} not found.");
        if (request.IsIssue) item.Issue(request.Quantity);
        else item.Restock(request.Quantity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateAdminRequestCommand(
    string RequestNumber,
    AdminRequestCategory Category,
    AdminRequestPriority Priority,
    string Subject,
    string Description,
    Guid? FacilityId = null,
    DateTime? NeededByDate = null) : IRequest<Guid>;

public sealed class CreateAdminRequestCommandValidator : AbstractValidator<CreateAdminRequestCommand>
{
    public CreateAdminRequestCommandValidator()
    {
        RuleFor(x => x.RequestNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1500);
    }
}

public sealed class CreateAdminRequestCommandHandler : IRequestHandler<CreateAdminRequestCommand, Guid>
{
    private readonly IAdministrationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateAdminRequestCommandHandler(IAdministrationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateAdminRequestCommand request, CancellationToken cancellationToken)
    {
        var req = AdminServiceRequest.Create(
            request.RequestNumber, request.Category, request.Priority, request.Subject,
            request.Description, _currentUser.UserId, _currentUser.OrganizationId,
            request.FacilityId, request.NeededByDate);
        _db.AdminServiceRequests.Add(req);
        await _db.SaveChangesAsync(cancellationToken);
        return req.Id;
    }
}

public sealed record ApproveAdminRequestCommand(Guid RequestId) : IRequest;

public sealed class ApproveAdminRequestCommandHandler : IRequestHandler<ApproveAdminRequestCommand>
{
    private readonly IAdministrationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ApproveAdminRequestCommandHandler(IAdministrationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ApproveAdminRequestCommand request, CancellationToken cancellationToken)
    {
        var req = await _db.AdminServiceRequests.FirstOrDefaultAsync(x => x.Id == request.RequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Admin request {request.RequestId} not found.");
        req.Approve(_currentUser.UserId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CompleteAdminRequestCommand(Guid RequestId, string? ResolutionNotes = null) : IRequest;

public sealed class CompleteAdminRequestCommandHandler : IRequestHandler<CompleteAdminRequestCommand>
{
    private readonly IAdministrationDbContext _db;
    public CompleteAdminRequestCommandHandler(IAdministrationDbContext db) => _db = db;

    public async Task Handle(CompleteAdminRequestCommand request, CancellationToken cancellationToken)
    {
        var req = await _db.AdminServiceRequests.FirstOrDefaultAsync(x => x.Id == request.RequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Admin request {request.RequestId} not found.");
        req.Complete(request.ResolutionNotes);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
