using FluentAssertions;
using NGO.PMS.FundAccounting.Domain.Entities;
using NGO.PMS.FundAccounting.Domain.Enums;
using Xunit;

namespace NGO.PMS.FundAccounting.Tests;

public class FinancialStatementsAndSubLedgerTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public void PayableBill_RecordPartialAndFullPayments_UpdatesStatusAndBalance()
    {
        var bill = PayableBill.Create(
            "BILL-2026-01", "Ethio Telecom", DateTime.UtcNow, DateTime.UtcNow.AddDays(30),
            10_000m, "ETB", "Field internet subscription", _orgId);

        bill.RecordPayment(4_000m);
        bill.BalanceDue.Should().Be(6_000m);
        bill.Status.Should().Be(SubLedgerEntryStatus.PartiallyPaid);

        bill.RecordPayment(6_000m);
        bill.BalanceDue.Should().Be(0m);
        bill.Status.Should().Be(SubLedgerEntryStatus.Paid);
    }

    [Fact]
    public void ReceivableInvoice_RecordReceipt_PreventsOverCollection()
    {
        var inv = ReceivableInvoice.Create(
            "INV-2026-01", "UNICEF Ethiopia", DateTime.UtcNow, DateTime.UtcNow.AddDays(15),
            250_000m, "ETB", "Q4 WASH Grant Tranche", _orgId);

        var act = () => inv.RecordReceipt(300_000m);
        act.Should().Throw<InvalidOperationException>();

        inv.RecordReceipt(250_000m);
        inv.Status.Should().Be(SubLedgerEntryStatus.Paid);
        inv.BalanceDue.Should().Be(0m);
    }
}
