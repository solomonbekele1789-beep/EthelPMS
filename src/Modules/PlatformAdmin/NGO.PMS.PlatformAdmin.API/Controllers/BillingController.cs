using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/billing")]
[Authorize(Policy = "SuperAdmin")]
public class BillingController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var totals = await conn.QueryAsync<CurrencySummaryRow>(
            """
            SELECT currency AS Currency,
                   COALESCE(SUM(CASE WHEN status <> 'Void' THEN amount ELSE 0 END), 0) AS TotalBilled,
                   COALESCE(SUM(CASE WHEN status = 'Paid' THEN amount ELSE 0 END), 0) AS TotalCollected,
                   COALESCE(SUM(CASE WHEN status IN ('Issued', 'Overdue') THEN amount ELSE 0 END), 0) AS Outstanding,
                   COUNT(1) FILTER (WHERE status = 'Overdue' OR (status = 'Issued' AND due_date < CURRENT_DATE))::int AS OverdueCount
            FROM platform.invoices
            WHERE is_deleted = false
            GROUP BY currency
            ORDER BY currency
            """);

        return Ok(totals);
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> ListInvoices(
        [FromQuery] Guid? tenantId = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var where = "WHERE i.is_deleted = false";
        if (tenantId.HasValue) where += " AND i.tenant_id = @TenantId";
        if (!string.IsNullOrWhiteSpace(status)) where += " AND i.status = @Status";

        var totalCount = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM platform.invoices i {where}",
            new { TenantId = tenantId, Status = status });

        var items = await conn.QueryAsync<InvoiceRow>(
            $"""
            SELECT i.id AS Id,
                   i.tenant_id AS TenantId,
                   t.name AS TenantName,
                   t.slug AS TenantSlug,
                   i.invoice_number AS InvoiceNumber,
                   i.currency AS Currency,
                   i.amount AS Amount,
                   i.status AS Status,
                   i.billing_period_start AS BillingPeriodStart,
                   i.billing_period_end AS BillingPeriodEnd,
                   i.due_date AS DueDate,
                   i.issued_at AS IssuedAt,
                   i.paid_at AS PaidAt,
                   i.notes AS Notes,
                   COALESCE((SELECT SUM(p.amount) FROM platform.payments p WHERE p.invoice_id = i.id), 0) AS PaidAmount,
                   i.created_at AS CreatedAt
            FROM platform.invoices i
            JOIN platform.tenants t ON t.id = i.tenant_id
            {where}
            ORDER BY i.created_at DESC
            LIMIT @PageSize OFFSET @Offset
            """,
            new { TenantId = tenantId, Status = status, PageSize = pageSize, Offset = (page - 1) * pageSize });

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            return BadRequest(new { message = "Invoice amount must be greater than zero." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var seq = await conn.ExecuteScalarAsync<long>("SELECT nextval('platform.invoice_number_seq')");
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{seq:D4}";
        var id = Guid.NewGuid();
        var status = request.IssueImmediately ? "Issued" : "Draft";
        var issuedAt = request.IssueImmediately ? DateTimeOffset.UtcNow : (DateTimeOffset?)null;

        await conn.ExecuteAsync(
            """
            INSERT INTO platform.invoices
                (id, tenant_id, invoice_number, currency, amount, status, billing_period_start, billing_period_end, due_date, issued_at, notes)
            VALUES
                (@Id, @TenantId, @InvoiceNumber, @Currency, @Amount, @Status, @Start, @End, @DueDate, @IssuedAt, @Notes)
            """,
            new
            {
                Id = id,
                request.TenantId,
                InvoiceNumber = invoiceNumber,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim().ToUpperInvariant(),
                request.Amount,
                Status = status,
                Start = request.BillingPeriodStart.ToDateTime(TimeOnly.MinValue),
                End = request.BillingPeriodEnd.ToDateTime(TimeOnly.MinValue),
                DueDate = request.DueDate.ToDateTime(TimeOnly.MinValue),
                IssuedAt = issuedAt,
                request.Notes
            });

        return Created(string.Empty, new { id, invoiceNumber, status });
    }

    [HttpPost("invoices/{id:guid}/issue")]
    public async Task<IActionResult> IssueInvoice(Guid id, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            "UPDATE platform.invoices SET status = 'Issued', issued_at = NOW(), updated_at = NOW() WHERE id = @Id AND status = 'Draft' AND is_deleted = false",
            new { Id = id });

        if (rows == 0) return BadRequest(new { message = "Invoice not found or not in Draft status." });
        return Ok(new { success = true, status = "Issued" });
    }

    [HttpPost("invoices/{id:guid}/void")]
    public async Task<IActionResult> VoidInvoice(Guid id, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            "UPDATE platform.invoices SET status = 'Void', updated_at = NOW() WHERE id = @Id AND status <> 'Paid' AND is_deleted = false",
            new { Id = id });

        if (rows == 0) return BadRequest(new { message = "Invoice not found or already Paid." });
        return Ok(new { success = true, status = "Void" });
    }

    [HttpGet("invoices/{id:guid}/payments")]
    public async Task<IActionResult> ListPayments(Guid id, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var payments = await conn.QueryAsync<PaymentRow>(
            """
            SELECT id AS Id, invoice_id AS InvoiceId, currency AS Currency, amount AS Amount,
                   payment_method AS PaymentMethod, reference_number AS ReferenceNumber,
                   received_at AS ReceivedAt, recorded_by AS RecordedBy, notes AS Notes
            FROM platform.payments
            WHERE invoice_id = @InvoiceId
            ORDER BY received_at DESC
            """,
            new { InvoiceId = id });

        return Ok(payments);
    }

    [HttpPost("invoices/{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            return BadRequest(new { message = "Payment amount must be greater than zero." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var invoice = await conn.QueryFirstOrDefaultAsync<InvoiceLookupRow>(
            "SELECT id AS Id, tenant_id AS TenantId, currency AS Currency, amount AS Amount, status AS Status FROM platform.invoices WHERE id = @Id AND is_deleted = false",
            new { Id = id });

        if (invoice is null) return NotFound(new { message = "Invoice not found." });
        if (invoice.Status == "Void") return BadRequest(new { message = "Cannot record payment on a voided invoice." });

        var paymentId = Guid.NewGuid();
        var recordedBy = User.FindFirstValue("email") ?? "superadmin";

        await conn.ExecuteAsync(
            """
            INSERT INTO platform.payments
                (id, invoice_id, tenant_id, currency, amount, payment_method, reference_number, received_at, recorded_by, notes)
            VALUES
                (@Id, @InvoiceId, @TenantId, @Currency, @Amount, @Method, @Ref, @ReceivedAt, @RecordedBy, @Notes)
            """,
            new
            {
                Id = paymentId,
                InvoiceId = invoice.Id,
                invoice.TenantId,
                invoice.Currency,
                request.Amount,
                Method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "BankTransfer" : request.PaymentMethod.Trim(),
                Ref = request.ReferenceNumber?.Trim(),
                ReceivedAt = request.ReceivedAt ?? DateTimeOffset.UtcNow,
                RecordedBy = recordedBy,
                request.Notes
            });

        var totalPaid = await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(SUM(amount), 0) FROM platform.payments WHERE invoice_id = @InvoiceId",
            new { InvoiceId = invoice.Id });

        var newStatus = invoice.Status;
        if (totalPaid >= invoice.Amount)
        {
            newStatus = "Paid";
            await conn.ExecuteAsync(
                "UPDATE platform.invoices SET status = 'Paid', paid_at = NOW(), updated_at = NOW() WHERE id = @Id",
                new { Id = invoice.Id });
        }

        return Created(string.Empty, new { id = paymentId, totalPaid, invoiceStatus = newStatus });
    }

    private sealed record InvoiceLookupRow(Guid Id, Guid TenantId, string Currency, decimal Amount, string Status);
    private sealed record CurrencySummaryRow(string Currency, decimal TotalBilled, decimal TotalCollected, decimal Outstanding, int OverdueCount);
    private sealed record InvoiceRow(
        Guid Id, Guid TenantId, string TenantName, string TenantSlug, string InvoiceNumber,
        string Currency, decimal Amount, string Status, DateTime BillingPeriodStart, DateTime BillingPeriodEnd,
        DateTime DueDate, DateTimeOffset? IssuedAt, DateTimeOffset? PaidAt, string? Notes,
        decimal PaidAmount, DateTimeOffset CreatedAt);
    private sealed record PaymentRow(
        Guid Id, Guid InvoiceId, string Currency, decimal Amount, string PaymentMethod,
        string? ReferenceNumber, DateTimeOffset ReceivedAt, string? RecordedBy, string? Notes);
}

public record CreateInvoiceRequest(
    Guid TenantId,
    string Currency,
    decimal Amount,
    DateOnly BillingPeriodStart,
    DateOnly BillingPeriodEnd,
    DateOnly DueDate,
    bool IssueImmediately = true,
    string? Notes = null);

public record RecordPaymentRequest(
    decimal Amount,
    string PaymentMethod,
    string? ReferenceNumber = null,
    DateTimeOffset? ReceivedAt = null,
    string? Notes = null);
