using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Application.DTOs;
using NGO.PMS.FundAccounting.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FundAccounting.Application.Commands.SubLedgers;

public sealed record CreatePayableBillCommand(
    string BillNumber,
    string VendorName,
    DateTime BillDate,
    DateTime DueDate,
    decimal Amount,
    string CurrencyCode,
    string Description,
    Guid? SupplierId = null,
    Guid? FundCodeId = null,
    Guid? ProjectId = null) : IRequest<Guid>;

public sealed class CreatePayableBillCommandValidator : AbstractValidator<CreatePayableBillCommand>
{
    public CreatePayableBillCommandValidator()
    {
        RuleFor(x => x.BillNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.VendorName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
    }
}

public sealed class CreatePayableBillCommandHandler : IRequestHandler<CreatePayableBillCommand, Guid>
{
    private readonly IFundAccountingDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreatePayableBillCommandHandler(IFundAccountingDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreatePayableBillCommand request, CancellationToken cancellationToken)
    {
        var bill = PayableBill.Create(
            request.BillNumber, request.VendorName, request.BillDate, request.DueDate,
            request.Amount, request.CurrencyCode, request.Description, _currentUser.OrganizationId,
            request.SupplierId, request.FundCodeId, request.ProjectId);
        _db.PayableBills.Add(bill);
        await _db.SaveChangesAsync(cancellationToken);
        return bill.Id;
    }
}

public sealed record RecordPayablePaymentCommand(Guid BillId, decimal PaymentAmount) : IRequest;

public sealed class RecordPayablePaymentCommandHandler : IRequestHandler<RecordPayablePaymentCommand>
{
    private readonly IFundAccountingDbContext _db;
    public RecordPayablePaymentCommandHandler(IFundAccountingDbContext db) => _db = db;

    public async Task Handle(RecordPayablePaymentCommand request, CancellationToken cancellationToken)
    {
        var bill = await _db.PayableBills.FirstOrDefaultAsync(x => x.Id == request.BillId, cancellationToken)
            ?? throw new KeyNotFoundException($"Payable bill {request.BillId} not found.");
        bill.RecordPayment(request.PaymentAmount);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ListPayableBillsQuery() : IRequest<IReadOnlyList<PayableBillDto>>;

public sealed class ListPayableBillsQueryHandler : IRequestHandler<ListPayableBillsQuery, IReadOnlyList<PayableBillDto>>
{
    private readonly IFundAccountingDbContext _db;
    public ListPayableBillsQueryHandler(IFundAccountingDbContext db) => _db = db;

    public async Task<IReadOnlyList<PayableBillDto>> Handle(ListPayableBillsQuery request, CancellationToken cancellationToken)
    {
        var items = await _db.PayableBills.AsNoTracking().OrderByDescending(x => x.DueDate).ToListAsync(cancellationToken);
        return items.Select(x => new PayableBillDto(
            x.Id, x.BillNumber, x.VendorName, x.BillDate, x.DueDate,
            x.Amount, x.PaidAmount, x.BalanceDue, x.CurrencyCode, x.Description, x.Status)).ToList();
    }
}

public sealed record CreateReceivableInvoiceCommand(
    string InvoiceNumber,
    string PayerName,
    DateTime InvoiceDate,
    DateTime DueDate,
    decimal Amount,
    string CurrencyCode,
    string Description,
    Guid? DonorId = null,
    Guid? GrantId = null,
    Guid? FundCodeId = null,
    Guid? ProjectId = null) : IRequest<Guid>;

public sealed class CreateReceivableInvoiceCommandValidator : AbstractValidator<CreateReceivableInvoiceCommand>
{
    public CreateReceivableInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.PayerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
    }
}

public sealed class CreateReceivableInvoiceCommandHandler : IRequestHandler<CreateReceivableInvoiceCommand, Guid>
{
    private readonly IFundAccountingDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateReceivableInvoiceCommandHandler(IFundAccountingDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateReceivableInvoiceCommand request, CancellationToken cancellationToken)
    {
        var inv = ReceivableInvoice.Create(
            request.InvoiceNumber, request.PayerName, request.InvoiceDate, request.DueDate,
            request.Amount, request.CurrencyCode, request.Description, _currentUser.OrganizationId,
            request.DonorId, request.GrantId, request.FundCodeId, request.ProjectId);
        _db.ReceivableInvoices.Add(inv);
        await _db.SaveChangesAsync(cancellationToken);
        return inv.Id;
    }
}

public sealed record RecordReceivableReceiptCommand(Guid InvoiceId, decimal ReceiptAmount) : IRequest;

public sealed class RecordReceivableReceiptCommandHandler : IRequestHandler<RecordReceivableReceiptCommand>
{
    private readonly IFundAccountingDbContext _db;
    public RecordReceivableReceiptCommandHandler(IFundAccountingDbContext db) => _db = db;

    public async Task Handle(RecordReceivableReceiptCommand request, CancellationToken cancellationToken)
    {
        var inv = await _db.ReceivableInvoices.FirstOrDefaultAsync(x => x.Id == request.InvoiceId, cancellationToken)
            ?? throw new KeyNotFoundException($"Receivable invoice {request.InvoiceId} not found.");
        inv.RecordReceipt(request.ReceiptAmount);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ListReceivableInvoicesQuery() : IRequest<IReadOnlyList<ReceivableInvoiceDto>>;

public sealed class ListReceivableInvoicesQueryHandler : IRequestHandler<ListReceivableInvoicesQuery, IReadOnlyList<ReceivableInvoiceDto>>
{
    private readonly IFundAccountingDbContext _db;
    public ListReceivableInvoicesQueryHandler(IFundAccountingDbContext db) => _db = db;

    public async Task<IReadOnlyList<ReceivableInvoiceDto>> Handle(ListReceivableInvoicesQuery request, CancellationToken cancellationToken)
    {
        var items = await _db.ReceivableInvoices.AsNoTracking().OrderByDescending(x => x.DueDate).ToListAsync(cancellationToken);
        return items.Select(x => new ReceivableInvoiceDto(
            x.Id, x.InvoiceNumber, x.PayerName, x.InvoiceDate, x.DueDate,
            x.Amount, x.ReceivedAmount, x.BalanceDue, x.CurrencyCode, x.Description, x.Status)).ToList();
    }
}
