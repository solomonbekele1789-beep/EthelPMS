namespace NGO.PMS.Contracts.Services;

/// <summary>
/// Cross-module read service contract for accounting data exports.
/// Defined in Contracts; implemented in FundAccounting.Infrastructure.
/// </summary>
public interface IFundAccountingReadService
{
    Task<List<JournalEntryExportRecord>> GetPostedJournalEntriesAsync(
        Guid organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);
}

public sealed record JournalEntryExportRecord(
    string ReferenceNumber,
    DateTime TransactionDate,
    string Description,
    string AccountCode,
    string AccountName,
    decimal DebitAmount,
    decimal CreditAmount,
    string? FundCode,
    string? ProjectCode,
    string? Memo);
