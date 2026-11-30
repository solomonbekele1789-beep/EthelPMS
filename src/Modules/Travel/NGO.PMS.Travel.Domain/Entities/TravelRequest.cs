using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Domain.Entities;

public class TravelRequest : AuditableEntity
{
    public string RequestNumber { get; private set; } = string.Empty;
    public Guid EmployeeId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? FundCodeId { get; private set; }
    public TravelType TravelType { get; private set; }
    public TransportMode TransportMode { get; private set; }
    public string Origin { get; private set; } = string.Empty;
    public string Destination { get; private set; } = string.Empty;
    public DateTime DepartureDate { get; private set; }
    public DateTime ReturnDate { get; private set; }
    public int TotalDays => (int)(ReturnDate - DepartureDate).TotalDays + 1;
    public string Purpose { get; private set; } = string.Empty;
    public decimal EstimatedPerDiem { get; private set; }
    public decimal EstimatedTransportCost { get; private set; }
    public decimal TotalEstimatedCost => EstimatedPerDiem + EstimatedTransportCost;
    public decimal RequestedAdvanceAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public TravelRequestStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid OrganizationId { get; private set; }

    private TravelRequest() { }

    public static TravelRequest Create(
        string requestNumber,
        Guid employeeId,
        Guid userId,
        Guid? projectId,
        Guid? fundCodeId,
        TravelType travelType,
        TransportMode transportMode,
        string origin,
        string destination,
        DateTime departureDate,
        DateTime returnDate,
        string purpose,
        decimal estimatedPerDiem,
        decimal estimatedTransportCost,
        decimal requestedAdvanceAmount,
        string currencyCode,
        Guid organizationId)
    {
        var request = new TravelRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = requestNumber,
            EmployeeId = employeeId,
            UserId = userId,
            ProjectId = projectId,
            FundCodeId = fundCodeId,
            TravelType = travelType,
            TransportMode = transportMode,
            Origin = origin,
            Destination = destination,
            DepartureDate = departureDate,
            ReturnDate = returnDate,
            Purpose = purpose,
            EstimatedPerDiem = estimatedPerDiem,
            EstimatedTransportCost = estimatedTransportCost,
            RequestedAdvanceAmount = requestedAdvanceAmount,
            CurrencyCode = currencyCode,
            Status = TravelRequestStatus.Draft,
            OrganizationId = organizationId
        };

        return request;
    }

    public void Submit()
    {
        if (Status != TravelRequestStatus.Draft)
            throw new InvalidOperationException("Only draft requests can be submitted.");

        Status = TravelRequestStatus.Submitted;
    }

    public void Approve(Guid approverId)
    {
        if (Status != TravelRequestStatus.Submitted)
            throw new InvalidOperationException("Only submitted requests can be approved.");

        Status = TravelRequestStatus.Approved;
        ApprovedBy = approverId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status != TravelRequestStatus.Submitted)
            throw new InvalidOperationException("Only submitted requests can be rejected.");

        Status = TravelRequestStatus.Rejected;
        RejectionReason = reason;
    }

    public void MarkAdvanceIssued()
    {
        if (Status != TravelRequestStatus.Approved)
            throw new InvalidOperationException("Advance can only be issued for approved requests.");

        Status = TravelRequestStatus.AdvanceIssued;
    }

    public void Complete()
    {
        if (Status != TravelRequestStatus.AdvanceIssued && Status != TravelRequestStatus.Approved)
            throw new InvalidOperationException("Only approved or advance-issued requests can be completed.");

        Status = TravelRequestStatus.Completed;
    }

    public void Cancel()
    {
        if (Status == TravelRequestStatus.Completed || Status == TravelRequestStatus.Settled)
            throw new InvalidOperationException("Cannot cancel completed or settled requests.");

        Status = TravelRequestStatus.Cancelled;
    }
}
