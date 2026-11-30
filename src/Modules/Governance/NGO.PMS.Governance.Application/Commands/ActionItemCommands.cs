using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Governance.Application.Abstractions;
using NGO.PMS.Governance.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Application.Commands;

public sealed record CreateActionItemCommand(
    Guid GovernanceMeetingId,
    string Title,
    string? Description = null,
    Guid? AssignedToUserId = null,
    DateTime? DueDate = null) : IRequest<Guid>;

public sealed class CreateActionItemCommandValidator : AbstractValidator<CreateActionItemCommand>
{
    public CreateActionItemCommandValidator()
    {
        RuleFor(x => x.GovernanceMeetingId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
    }
}

public sealed class CreateActionItemCommandHandler : IRequestHandler<CreateActionItemCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateActionItemCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateActionItemCommand request, CancellationToken cancellationToken)
    {
        var actionItem = ActionItem.Create(
            request.GovernanceMeetingId,
            request.Title,
            _currentUser.OrganizationId,
            request.Description,
            request.AssignedToUserId,
            request.DueDate);

        _db.ActionItems.Add(actionItem);
        await _db.SaveChangesAsync(cancellationToken);
        return actionItem.Id;
    }
}

public sealed record CompleteActionItemCommand(Guid ActionItemId) : IRequest;

public sealed class CompleteActionItemCommandHandler : IRequestHandler<CompleteActionItemCommand>
{
    private readonly IGovernanceDbContext _db;
    public CompleteActionItemCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(CompleteActionItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _db.ActionItems.FirstOrDefaultAsync(x => x.Id == request.ActionItemId, cancellationToken)
            ?? throw new KeyNotFoundException($"Action item {request.ActionItemId} not found.");
        item.MarkAsCompleted();
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ListActionItemsQuery(Guid MeetingId) : IRequest<List<ActionItemDto>>;

public sealed record ActionItemDto(
    Guid Id,
    Guid GovernanceMeetingId,
    string Title,
    string? Description,
    Guid? AssignedToUserId,
    DateTime? DueDate,
    bool IsCompleted,
    DateTime? CompletedAt,
    bool IsOverdue);

public sealed class ListActionItemsQueryHandler : IRequestHandler<ListActionItemsQuery, List<ActionItemDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListActionItemsQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<List<ActionItemDto>> Handle(ListActionItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _db.ActionItems
            .Where(x => x.GovernanceMeetingId == request.MeetingId)
            .OrderBy(x => x.DueDate)
            .ToListAsync(cancellationToken);

        return items.Select(x => new ActionItemDto(
            x.Id, x.GovernanceMeetingId, x.Title, x.Description,
            x.AssignedToUserId, x.DueDate, x.IsCompleted, x.CompletedAt, x.IsOverdue()))
            .ToList();
    }
}
