using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.FundAccounting.Application.Commands.SubLedgers;
using NGO.PMS.FundAccounting.Application.Queries.FinancialStatements;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.FundAccounting.API.Controllers;

[ApiController]
[Route("api/v1/finance/statements")]
[Authorize]
[RequireModule("fundaccounting")]
public class FinancialStatementsController : ControllerBase
{
    private readonly ISender _sender;
    public FinancialStatementsController(ISender sender) => _sender = sender;

    [HttpGet("trial-balance")]
    [RequirePermission("fundacct.journals.read")]
    public async Task<IActionResult> TrialBalance([FromQuery] DateTime? asOfDate = null, [FromQuery] Guid? fundCodeId = null)
        => Ok(await _sender.Send(new GetTrialBalanceQuery(asOfDate, fundCodeId), HttpContext.RequestAborted));

    [HttpGet("income-expenditure")]
    [RequirePermission("fundacct.journals.read")]
    public async Task<IActionResult> IncomeAndExpenditure(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? fundCodeId = null)
    {
        var start = fromDate ?? new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = toDate ?? DateTime.UtcNow;
        return Ok(await _sender.Send(new GetIncomeAndExpenditureQuery(start, end, fundCodeId), HttpContext.RequestAborted));
    }

    [HttpGet("balance-sheet")]
    [RequirePermission("fundacct.journals.read")]
    public async Task<IActionResult> BalanceSheet([FromQuery] DateTime? asOfDate = null, [FromQuery] Guid? fundCodeId = null)
        => Ok(await _sender.Send(new GetBalanceSheetQuery(asOfDate, fundCodeId), HttpContext.RequestAborted));
}

[ApiController]
[Route("api/v1/finance")]
[Authorize]
[RequireModule("fundaccounting")]
public class SubLedgersController : ControllerBase
{
    private readonly ISender _sender;
    public SubLedgersController(ISender sender) => _sender = sender;

    [HttpGet("payables")]
    [RequirePermission("fundacct.journals.read")]
    public async Task<IActionResult> ListPayables() => Ok(await _sender.Send(new ListPayableBillsQuery(), HttpContext.RequestAborted));

    [HttpPost("payables")]
    [RequirePermission("fundacct.journals.create")]
    public async Task<IActionResult> CreatePayable(CreatePayableBillCommand command)
    {
        var id = await _sender.Send(command, HttpContext.RequestAborted);
        return Created($"api/v1/finance/payables/{id}", new { id });
    }

    [HttpPost("payables/{id:guid}/pay")]
    [RequirePermission("fundacct.journals.create")]
    public async Task<IActionResult> PayBill(Guid id, RecordPayablePaymentCommand command)
    {
        if (id != command.BillId) return BadRequest();
        await _sender.Send(command, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("receivables")]
    [RequirePermission("fundacct.journals.read")]
    public async Task<IActionResult> ListReceivables() => Ok(await _sender.Send(new ListReceivableInvoicesQuery(), HttpContext.RequestAborted));

    [HttpPost("receivables")]
    [RequirePermission("fundacct.journals.create")]
    public async Task<IActionResult> CreateReceivable(CreateReceivableInvoiceCommand command)
    {
        var id = await _sender.Send(command, HttpContext.RequestAborted);
        return Created($"api/v1/finance/receivables/{id}", new { id });
    }

    [HttpPost("receivables/{id:guid}/receive")]
    [RequirePermission("fundacct.journals.create")]
    public async Task<IActionResult> ReceivePayment(Guid id, RecordReceivableReceiptCommand command)
    {
        if (id != command.InvoiceId) return BadRequest();
        await _sender.Send(command, HttpContext.RequestAborted);
        return NoContent();
    }
}
