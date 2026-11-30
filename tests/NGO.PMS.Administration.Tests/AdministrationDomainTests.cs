using FluentAssertions;
using NGO.PMS.Administration.Domain.Entities;
using NGO.PMS.Administration.Domain.Enums;
using Xunit;

namespace NGO.PMS.Administration.Tests;

public class AdministrationDomainTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public void OfficeSupplyItem_IssueAndRestock_TracksReorderThreshold()
    {
        var item = OfficeSupplyItem.Create(
            "SUP-A4", "A4 Printing Paper", "Stationery", "Ream", 25m, 10m, _orgId);

        item.Issue(18m);
        item.QuantityOnHand.Should().Be(7m);
        item.NeedsReorder.Should().BeTrue();

        item.Restock(15m);
        item.QuantityOnHand.Should().Be(22m);
        item.NeedsReorder.Should().BeFalse();
    }

    [Fact]
    public void AdminServiceRequest_ApproveAndComplete_TransitionsStatus()
    {
        var req = AdminServiceRequest.Create(
            "ADM-2026-01", AdminRequestCategory.VehicleBooking, AdminRequestPriority.High,
            "Field visit vehicle for Hawassa", "Need 4x4 vehicle for 3-day MEAL supervision.",
            Guid.NewGuid(), _orgId);

        req.Status.Should().Be(AdminRequestStatus.Submitted);
        req.Approve(Guid.NewGuid());
        req.Status.Should().Be(AdminRequestStatus.Approved);

        req.Complete("Assigned Toyota Land Cruiser Plate AA-3-12345");
        req.Status.Should().Be(AdminRequestStatus.Completed);
    }
}
