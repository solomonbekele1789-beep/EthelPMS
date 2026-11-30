using FluentValidation;
using MediatR;
using NGO.PMS.Documents.Application.Abstractions;
using NGO.PMS.Documents.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Documents.Application.Commands;

public record CreateContractRecordCommand(
    string ContractNumber,
    string Title,
    ContractCategory Category,
    string CounterpartyName,
    DateTime StartDate,
    DateTime EndDate,
    int RenewalNoticeDays,
    Guid? ReferenceEntityId = null,
    decimal? ContractValue = null,
    string? CurrencyCode = null,
    bool AutoRenew = false,
    Guid? DocumentId = null) : IRequest<Guid>;

public class CreateContractRecordCommandValidator : AbstractValidator<CreateContractRecordCommand>
{
    public CreateContractRecordCommandValidator()
    {
        RuleFor(x => x.ContractNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CounterpartyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate);
        RuleFor(x => x.RenewalNoticeDays).GreaterThanOrEqualTo(0);
    }
}

public class CreateContractRecordCommandHandler : IRequestHandler<CreateContractRecordCommand, Guid>
{
    private readonly IDocumentsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateContractRecordCommandHandler(IDocumentsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateContractRecordCommand request, CancellationToken cancellationToken)
    {
        var contract = ContractRecord.Create(
            request.ContractNumber,
            request.Title,
            request.Category,
            request.CounterpartyName,
            request.StartDate,
            request.EndDate,
            request.RenewalNoticeDays,
            _currentUser.OrganizationId,
            request.ReferenceEntityId,
            request.ContractValue,
            request.CurrencyCode,
            request.AutoRenew,
            request.DocumentId);

        _db.ContractRecords.Add(contract);
        await _db.SaveChangesAsync(cancellationToken);

        return contract.Id;
    }
}
