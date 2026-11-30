using FluentAssertions;
using NGO.PMS.Travel.Domain.Entities;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Tests.Domain;

public class TravelRequestTests
{
    [Fact]
    public void Create_ShouldInitializeWithDraftStatus()
    {
        // Arrange & Act
        var travelRequest = TravelRequest.Create(
            "TRV-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            TravelType.DomesticField,
            TransportMode.OrganizationVehicle,
            "Addis Ababa",
            "Hawassa",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(3),
            "Field visit for project monitoring",
            1500m,
            500m,
            1000m,
            "ETB",
            Guid.NewGuid()
        );

        // Assert
        travelRequest.Status.Should().Be(TravelRequestStatus.Draft);
        travelRequest.RequestNumber.Should().Be("TRV-001");
    }

    [Fact]
    public void Submit_ShouldChangeStatusToSubmitted()
    {
        // Arrange
        var travelRequest = TravelRequest.Create(
            "TRV-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            TravelType.DomesticField,
            TransportMode.OrganizationVehicle,
            "Addis Ababa",
            "Hawassa",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(3),
            "Field visit",
            1500m,
            500m,
            1000m,
            "ETB",
            Guid.NewGuid()
        );

        // Act
        travelRequest.Submit();

        // Assert
        travelRequest.Status.Should().Be(TravelRequestStatus.Submitted);
    }

    [Fact]
    public void Approve_ShouldChangeStatusToApproved()
    {
        // Arrange
        var approverId = Guid.NewGuid();
        var travelRequest = TravelRequest.Create(
            "TRV-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            TravelType.DomesticField,
            TransportMode.OrganizationVehicle,
            "Addis Ababa",
            "Hawassa",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(3),
            "Field visit",
            1500m,
            500m,
            1000m,
            "ETB",
            Guid.NewGuid()
        );
        travelRequest.Submit();

        // Act
        travelRequest.Approve(approverId);

        // Assert
        travelRequest.Status.Should().Be(TravelRequestStatus.Approved);
        travelRequest.ApprovedBy.Should().Be(approverId);
        travelRequest.ApprovedAt.Should().NotBeNull();
    }

    [Fact]
    public void Approve_WhenNotSubmitted_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var travelRequest = TravelRequest.Create(
            "TRV-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            TravelType.DomesticField,
            TransportMode.OrganizationVehicle,
            "Addis Ababa",
            "Hawassa",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(3),
            "Field visit",
            1500m,
            500m,
            1000m,
            "ETB",
            Guid.NewGuid()
        );

        // Act & Assert
        var act = () => travelRequest.Approve(Guid.NewGuid());
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Only submitted requests can be approved.");
    }

    [Fact]
    public void TotalDays_ShouldCalculateCorrectly()
    {
        // Arrange
        var departureDate = new DateTime(2026, 11, 20);
        var returnDate = new DateTime(2026, 11, 25);

        var travelRequest = TravelRequest.Create(
            "TRV-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            TravelType.DomesticRegional,
            TransportMode.DomesticFlight,
            "Addis Ababa",
            "Mekelle",
            departureDate,
            returnDate,
            "Regional training",
            3000m,
            1500m,
            2000m,
            "ETB",
            Guid.NewGuid()
        );

        // Assert
        travelRequest.TotalDays.Should().Be(6); // 20-25 inclusive
    }
}
