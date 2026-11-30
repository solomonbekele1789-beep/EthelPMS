using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.Services;
using NGO.PMS.FundAccounting.Domain.Enums;
using NGO.PMS.FundAccounting.Infrastructure.Persistence;

namespace NGO.PMS.FundAccounting.Infrastructure.Services;

public class FundAccountingReadService : IFundAccountingReadService
{
    private readonly FundAccountingDbContext _db;

    public FundAccountingReadService(FundAccountingDbContext db)
    {
        _db = db;
    }

    public async Task<List<JournalEntryExportRecord>> GetPostedJournalEntriesAsync(
        Guid organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        var from = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var to = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var entries = await _db.JournalEntries
            .Where(je =>
                je.OrganizationId == organizationId &&
                je.Status == JournalEntryStatus.Posted &&
                je.TransactionDate >= from &&
                je.TransactionDate <= to)
            .Include(je => je.Lines)
            .OrderBy(je => je.TransactionDate)
            .ThenBy(je => je.ReferenceNumber)
            .ToListAsync(cancellationToken);

        // Load ChartOfAccounts lookup
        var accountIds = entries.SelectMany(e => e.Lines).Select(l => l.AccountId).Distinct().ToList();
        var accounts = await _db.ChartOfAccounts
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => new { a.AccountCode, a.AccountName }, cancellationToken);

        // Load FundCode lookup
        var fundCodeIds = entries.SelectMany(e => e.Lines)
            .Where(l => l.FundCodeId.HasValue)
            .Select(l => l.FundCodeId!.Value)
            .Distinct()
            .ToList();
        var fundCodes = fundCodeIds.Count > 0
            ? await _db.FundCodes
                .Where(f => fundCodeIds.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Code, cancellationToken)
            : new Dictionary<Guid, string>();

        var records = new List<JournalEntryExportRecord>();

        foreach (var entry in entries)
        {
            foreach (var line in entry.Lines)
            {
                accounts.TryGetValue(line.AccountId, out var account);
                fundCodes.TryGetValue(line.FundCodeId ?? Guid.Empty, out var fundCode);

                records.Add(new JournalEntryExportRecord(
                    ReferenceNumber: entry.ReferenceNumber,
                    TransactionDate: entry.TransactionDate,
                    Description: line.Description ?? entry.Description,
                    AccountCode: account?.AccountCode ?? line.AccountId.ToString(),
                    AccountName: account?.AccountName ?? "Unknown Account",
                    DebitAmount: line.DebitAmount,
                    CreditAmount: line.CreditAmount,
                    FundCode: fundCode,
                    ProjectCode: null,
                    Memo: entry.Memo));
            }
        }

        return records;
    }
}
