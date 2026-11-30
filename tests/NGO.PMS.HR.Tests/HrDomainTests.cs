using FluentAssertions;
using NGO.PMS.HR.Domain.Entities;
using NGO.PMS.HR.Domain.Enums;
using Xunit;

namespace NGO.PMS.HR.Tests;

public class HrDomainTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public void DepartmentAndPosition_Create_NormalizesCodes()
    {
        var dept = Department.Create("prog", "Programmes", _orgId);
        var pos = Position.Create("pm-01", "Project Manager", dept.Id, _orgId, "G7", 35_000m, 55_000m);

        dept.Code.Should().Be("PROG");
        pos.Code.Should().Be("PM-01");
        pos.CurrencyCode.Should().Be("ETB");
    }

    [Fact]
    public void Employee_CreateAndTerminate_UpdatesStatusAndDate()
    {
        var emp = Employee.Create(
            "emp-001", "Hanna", "Tadesse", "hanna@ngo.org",
            Guid.NewGuid(), Guid.NewGuid(), EmploymentType.FullTime,
            DateTime.UtcNow.AddYears(-1), _orgId);

        emp.FullName.Should().Be("Hanna Tadesse");
        emp.Status.Should().Be(EmploymentStatus.Active);

        emp.Terminate(DateTime.UtcNow);
        emp.Status.Should().Be(EmploymentStatus.Terminated);
        emp.TerminationDate.Should().NotBeNull();
    }

    [Fact]
    public void EmploymentContract_CreateAndActivate_ValidatesFteAndTransitions()
    {
        var contract = EmploymentContract.Create(
            "CTR-2026-01", Guid.NewGuid(), DateTime.UtcNow, 42_000m, "ETB", 100m,
            _orgId, DateTime.UtcNow.AddYears(1));

        contract.Status.Should().Be(ContractStatus.Draft);
        contract.Activate();
        contract.Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public void LeaveRequest_CreateAndApprove_ComputesInclusiveDays()
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);
        var leave = LeaveRequest.Create(Guid.NewGuid(), LeaveType.Annual, start, end, _orgId, "Annual rest");

        leave.TotalDays.Should().Be(5m);
        leave.Approve(Guid.NewGuid());
        leave.Status.Should().Be(LeaveRequestStatus.Approved);
    }
}
