using System.Text;
using MediatR;
using NGO.PMS.Contracts.Services;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.ImportExport.Application.Queries.AccountingExports;

/// <summary>
/// Returns a QuickBooks IIF-compatible CSV containing all posted journal entries
/// for the given date range. Uses the cross-module IFundAccountingReadService contract.
/// </summary>
public record ExportJournalEntriesToQuickBooksCsvQuery(
    DateOnly FromDate,
    DateOnly ToDate) : IRequest<byte[]>;

public class ExportJournalEntriesToQuickBooksCsvQueryHandler
    : IRequestHandler<ExportJournalEntriesToQuickBooksCsvQuery, byte[]>
{
    private readonly IFundAccountingReadService _accountingService;
    private readonly ICurrentUserService _currentUser;

    public ExportJournalEntriesToQuickBooksCsvQueryHandler(
        IFundAccountingReadService accountingService,
        ICurrentUserService currentUser)
    {
        _accountingService = accountingService;
        _currentUser = currentUser;
    }

    public async Task<byte[]> Handle(
        ExportJournalEntriesToQuickBooksCsvQuery request,
        CancellationToken cancellationToken)
    {
        var entries = await _accountingService.GetPostedJournalEntriesAsync(
            _currentUser.OrganizationId,
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var sb = new StringBuilder();

        // QuickBooks General Journal IIF header
        sb.AppendLine("!TRNS\tTRNSTYPE\tDATE\tACCNT\tAMOUNT\tMEMO\tCLASS");
        sb.AppendLine("!SPL\tTRNSTYPE\tDATE\tACCNT\tAMOUNT\tMEMO\tCLASS");
        sb.AppendLine("!ENDTRNS");

        var grouped = entries.GroupBy(e => e.ReferenceNumber);

        foreach (var group in grouped)
        {
            var first = group.First();
            var date = first.TransactionDate.ToString("MM/dd/yyyy");

            foreach (var line in group)
            {
                // Positive amounts are debits, negative are credits in QB IIF
                var amount = line.DebitAmount > 0 ? line.DebitAmount : -line.CreditAmount;
                var memo = EscapeField(line.Memo ?? line.Description);
                var fundClass = EscapeField(line.FundCode ?? string.Empty);
                var account = EscapeField(line.AccountName);

                sb.AppendLine($"SPL\tGENERAL JOURNAL\t{date}\t{account}\t{amount:F2}\t{memo}\t{fundClass}");
            }

            sb.AppendLine("ENDTRNS");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string EscapeField(string value)
        => value.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
}
