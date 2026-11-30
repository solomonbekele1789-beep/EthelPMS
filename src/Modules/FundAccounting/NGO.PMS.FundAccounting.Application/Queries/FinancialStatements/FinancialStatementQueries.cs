using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Application.DTOs;
using NGO.PMS.FundAccounting.Domain.Enums;

namespace NGO.PMS.FundAccounting.Application.Queries.FinancialStatements;

public sealed record GetTrialBalanceQuery(DateTime? AsOfDate = null, Guid? FundCodeId = null) : IRequest<TrialBalanceDto>;

public sealed class GetTrialBalanceQueryHandler : IRequestHandler<GetTrialBalanceQuery, TrialBalanceDto>
{
    private readonly IFundAccountingDbContext _db;
    public GetTrialBalanceQueryHandler(IFundAccountingDbContext db) => _db = db;

    public async Task<TrialBalanceDto> Handle(GetTrialBalanceQuery request, CancellationToken cancellationToken)
    {
        var asOf = DateTime.SpecifyKind((request.AsOfDate ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var accounts = await _db.ChartOfAccounts.AsNoTracking()
            .OrderBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        var postedEntryIds = await _db.JournalEntries.AsNoTracking()
            .Where(j => j.Status == JournalEntryStatus.Posted && j.TransactionDate <= asOf)
            .Select(j => j.Id)
            .ToListAsync(cancellationToken);

        var linesQuery = _db.JournalLines.AsNoTracking()
            .Where(l => postedEntryIds.Contains(l.JournalEntryId));

        if (request.FundCodeId.HasValue)
            linesQuery = linesQuery.Where(l => l.FundCodeId == request.FundCodeId.Value);

        var grouped = await linesQuery
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        var rows = new List<TrialBalanceRowDto>();
        foreach (var acct in accounts)
        {
            if (!grouped.TryGetValue(acct.Id, out var totals)) continue;
            var net = acct.AccountType is AccountType.Asset or AccountType.Expense
                ? totals.Debit - totals.Credit
                : totals.Credit - totals.Debit;
            rows.Add(new TrialBalanceRowDto(acct.Id, acct.AccountCode, acct.AccountName, acct.AccountType, totals.Debit, totals.Credit, net));
        }

        var grandDebit = rows.Sum(r => r.TotalDebit);
        var grandCredit = rows.Sum(r => r.TotalCredit);
        return new TrialBalanceDto(asOf, request.FundCodeId, grandDebit, grandCredit, grandDebit == grandCredit, rows);
    }
}

public sealed record GetIncomeAndExpenditureQuery(DateTime FromDate, DateTime ToDate, Guid? FundCodeId = null)
    : IRequest<IncomeAndExpenditureDto>;

public sealed class GetIncomeAndExpenditureQueryHandler : IRequestHandler<GetIncomeAndExpenditureQuery, IncomeAndExpenditureDto>
{
    private readonly IFundAccountingDbContext _db;
    public GetIncomeAndExpenditureQueryHandler(IFundAccountingDbContext db) => _db = db;

    public async Task<IncomeAndExpenditureDto> Handle(GetIncomeAndExpenditureQuery request, CancellationToken cancellationToken)
    {
        var from = DateTime.SpecifyKind(request.FromDate.Date, DateTimeKind.Utc);
        var to = DateTime.SpecifyKind(request.ToDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var accounts = await _db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.AccountType == AccountType.Revenue || a.AccountType == AccountType.Expense)
            .OrderBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        var postedEntryIds = await _db.JournalEntries.AsNoTracking()
            .Where(j => j.Status == JournalEntryStatus.Posted && j.TransactionDate >= from && j.TransactionDate <= to)
            .Select(j => j.Id)
            .ToListAsync(cancellationToken);

        var linesQuery = _db.JournalLines.AsNoTracking()
            .Where(l => postedEntryIds.Contains(l.JournalEntryId));
        if (request.FundCodeId.HasValue)
            linesQuery = linesQuery.Where(l => l.FundCodeId == request.FundCodeId.Value);

        var grouped = await linesQuery
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        var revLines = new List<StatementLineDto>();
        var expLines = new List<StatementLineDto>();

        foreach (var acct in accounts)
        {
            if (!grouped.TryGetValue(acct.Id, out var totals)) continue;
            if (acct.AccountType == AccountType.Revenue)
                revLines.Add(new StatementLineDto(acct.Id, acct.AccountCode, acct.AccountName, totals.Credit - totals.Debit));
            else
                expLines.Add(new StatementLineDto(acct.Id, acct.AccountCode, acct.AccountName, totals.Debit - totals.Credit));
        }

        var totalRev = revLines.Sum(x => x.Amount);
        var totalExp = expLines.Sum(x => x.Amount);
        return new IncomeAndExpenditureDto(from, to, request.FundCodeId, revLines, expLines, totalRev, totalExp, totalRev - totalExp);
    }
}

public sealed record GetBalanceSheetQuery(DateTime? AsOfDate = null, Guid? FundCodeId = null) : IRequest<BalanceSheetDto>;

public sealed class GetBalanceSheetQueryHandler : IRequestHandler<GetBalanceSheetQuery, BalanceSheetDto>
{
    private readonly IFundAccountingDbContext _db;
    public GetBalanceSheetQueryHandler(IFundAccountingDbContext db) => _db = db;

    public async Task<BalanceSheetDto> Handle(GetBalanceSheetQuery request, CancellationToken cancellationToken)
    {
        var asOf = DateTime.SpecifyKind((request.AsOfDate ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var accounts = await _db.ChartOfAccounts.AsNoTracking()
            .OrderBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        var postedEntryIds = await _db.JournalEntries.AsNoTracking()
            .Where(j => j.Status == JournalEntryStatus.Posted && j.TransactionDate <= asOf)
            .Select(j => j.Id)
            .ToListAsync(cancellationToken);

        var linesQuery = _db.JournalLines.AsNoTracking()
            .Where(l => postedEntryIds.Contains(l.JournalEntryId));
        if (request.FundCodeId.HasValue)
            linesQuery = linesQuery.Where(l => l.FundCodeId == request.FundCodeId.Value);

        var grouped = await linesQuery
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        var assets = new List<StatementLineDto>();
        var liabilities = new List<StatementLineDto>();
        var netAssets = new List<StatementLineDto>();
        decimal revenueTotal = 0m;
        decimal expenseTotal = 0m;

        foreach (var acct in accounts)
        {
            if (!grouped.TryGetValue(acct.Id, out var totals)) continue;
            switch (acct.AccountType)
            {
                case AccountType.Asset:
                    assets.Add(new StatementLineDto(acct.Id, acct.AccountCode, acct.AccountName, totals.Debit - totals.Credit));
                    break;
                case AccountType.Liability:
                    liabilities.Add(new StatementLineDto(acct.Id, acct.AccountCode, acct.AccountName, totals.Credit - totals.Debit));
                    break;
                case AccountType.NetAssets:
                    netAssets.Add(new StatementLineDto(acct.Id, acct.AccountCode, acct.AccountName, totals.Credit - totals.Debit));
                    break;
                case AccountType.Revenue:
                    revenueTotal += totals.Credit - totals.Debit;
                    break;
                case AccountType.Expense:
                    expenseTotal += totals.Debit - totals.Credit;
                    break;
            }
        }

        var totalAssets = assets.Sum(x => x.Amount);
        var totalLiab = liabilities.Sum(x => x.Amount);
        var totalNet = netAssets.Sum(x => x.Amount);
        var surplus = revenueTotal - expenseTotal;
        var totalLiabAndNet = totalLiab + totalNet + surplus;

        return new BalanceSheetDto(
            asOf, request.FundCodeId, assets, liabilities, netAssets,
            totalAssets, totalLiab, totalNet, surplus, totalLiabAndNet,
            totalAssets == totalLiabAndNet);
    }
}
