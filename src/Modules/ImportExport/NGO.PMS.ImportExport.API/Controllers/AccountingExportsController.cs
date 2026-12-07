using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.ImportExport.Application.Queries.AccountingExports;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.ImportExport.API.Controllers;

/// <summary>
/// Provides download endpoints for accounting exports compatible with
/// QuickBooks (IIF format) and Sage 50 / Peachtree (CSV format).
/// </summary>
[ApiController]
[Route("api/v1/import-export/accounting-exports")]
[Authorize]
[RequireModule("importexport")]
public class AccountingExportsController : ControllerBase
{
    private readonly ISender _sender;

    public AccountingExportsController(ISender sender) => _sender = sender;

    /// <summary>
    /// Downloads posted journal entries in QuickBooks IIF tab-delimited format.
    /// </summary>
    [HttpGet("quickbooks")]
    [RequirePermission("importexport.export.read")]
    public async Task<IActionResult> ExportToQuickBooks(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate)
    {
        var csvBytes = await _sender.Send(new ExportJournalEntriesToQuickBooksCsvQuery(fromDate, toDate), HttpContext.RequestAborted);
        var filename = $"quickbooks_journal_{fromDate:yyyy-MM-dd}_{toDate:yyyy-MM-dd}.iif";
        return File(csvBytes, "text/plain; charset=utf-8", filename);
    }

    /// <summary>
    /// Downloads posted journal entries in Sage 50 / Peachtree CSV format.
    /// </summary>
    [HttpGet("peachtree")]
    [RequirePermission("importexport.export.read")]
    public async Task<IActionResult> ExportToPeachtree(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate)
    {
        var csvBytes = await _sender.Send(new ExportJournalEntriesToPeachtreeCsvQuery(fromDate, toDate), HttpContext.RequestAborted);
        var filename = $"peachtree_journal_{fromDate:yyyy-MM-dd}_{toDate:yyyy-MM-dd}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", filename);
    }
}
