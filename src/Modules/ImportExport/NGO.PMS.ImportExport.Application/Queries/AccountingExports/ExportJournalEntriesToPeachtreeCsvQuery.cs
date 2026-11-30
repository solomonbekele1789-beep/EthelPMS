using System.Text;
using MediatR;
using NGO.PMS.Contracts.Services;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.ImportExport.Application.Queries.AccountingExports;

/// <summary>
/// Returns a Sage 50 / Peachtree-compatible CSV containing all posted journal entries
/// for the given date range. Uses the cross-module IFundAccountingReadService contract.
/// </summary>
public record ExportJournalEntriesToPeachtreeCsvQuery(
    DateOnly FromDate,
    DateOnly ToDate) : IRequest<byte[]>;

public class ExportJournalEntriesToPeachtreeCsvQueryHandler
    : IRequestHandler<ExportJournalEntriesToPeachtreeCsvQuery, byte[]>
{
    private readonly IFundAccountingReadService _accountingService;
    private readonly ICurrentUserService _currentUser;

    public ExportJournalEntriesToPeachtreeCsvQueryHandler(
        IFundAccountingReadService accountingService,
        ICurrentUserService currentUser)
    {
        _accountingService = accountingService;
        _currentUser = currentUser;
    }

    public async Task<byte[]> Handle(
        ExportJournalEntriesToPeachtreeCsvQuery request,
        CancellationToken cancellationToken)
    {
        var entries = await _accountingService.GetPostedJournalEntriesAsync(
            _currentUser.OrganizationId,
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var sb = new StringBuilder();

        // Sage 50 / Peachtree General Journal CSV format
        sb.AppendLine("\"Journal Entry ID\",\"Date\",\"Reference\",\"Account ID\",\"Account Description\",\"Debit\",\"Credit\",\"Description\",\"Project/Fund\"");

        int counter = 1;
        var grouped = entries.GroupBy(e => e.ReferenceNumber);

        foreach (var group in grouped)
        {
            var first = group.First();
            var date = first.TransactionDate.ToString("MM/dd/yyyy");
            var refNum = EscapeField(group.Key);

            foreach (var line in group)
            {
                sb.AppendLine(string.Join(",",
                    Quote($"GJ-{counter:D6}"),
                    Quote(date),
                    Quote(refNum),
                    Quote(line.AccountCode),
                    Quote(line.AccountName),
                    line.DebitAmount.ToString("F2"),
                    line.CreditAmount.ToString("F2"),
                    Quote(line.Description),
                    Quote(line.FundCode ?? line.ProjectCode ?? string.Empty)));
            }

            counter++;
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Quote(string value)
        => $"\"{EscapeField(value)}\"";

    private static string EscapeField(string value)
        => value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
}
