using AutoMapper;
using FluentValidation;
using MediatR;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Application.DTOs;
using NGO.PMS.Travel.Domain.Entities;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Application.Features.TravelRequests.Commands;

public record CreateTravelRequestCommand : IRequest<TravelRequestDto>
{
    public Guid EmployeeId { get; init; }
    public Guid UserId { get; init; }
    public Guid? ProjectId { get; init; }
    public Guid? FundCodeId { get; init; }
    public TravelType TravelType { get; init; }
    public TransportMode TransportMode { get; init; }
    public string Origin { get; init; } = string.Empty;
    public string Destination { get; init; } = string.Empty;
    public DateTime DepartureDate { get; init; }
    public DateTime ReturnDate { get; init; }
    public string Purpose { get; init; } = string.Empty;
    public decimal EstimatedPerDiem { get; init; }
    public decimal EstimatedTransportCost { get; init; }
    public decimal RequestedAdvanceAmount { get; init; }
    public string CurrencyCode { get; init; } = "ETB";
}

public class CreateTravelRequestCommandValidator : AbstractValidator<CreateTravelRequestCommand>
{
    public CreateTravelRequestCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Origin).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Destination).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DepartureDate).NotEmpty();
        RuleFor(x => x.ReturnDate).GreaterThanOrEqualTo(x => x.DepartureDate);
        RuleFor(x => x.Purpose).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.EstimatedPerDiem).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EstimatedTransportCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RequestedAdvanceAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().MaximumLength(3);
    }
}

public class CreateTravelRequestCommandHandler : IRequestHandler<CreateTravelRequestCommand, TravelRequestDto>
{
    private readonly ITravelDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public CreateTravelRequestCommandHandler(ITravelDbContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<TravelRequestDto> Handle(CreateTravelRequestCommand request, CancellationToken cancellationToken)
    {
        var organizationId = _currentUser.OrganizationId;
        var requestNumber = $"TRV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        var travelRequest = TravelRequest.Create(
            requestNumber,
            request.EmployeeId,
            request.UserId,
            request.ProjectId,
            request.FundCodeId,
            request.TravelType,
            request.TransportMode,
            request.Origin,
            request.Destination,
            request.DepartureDate,
            request.ReturnDate,
            request.Purpose,
            request.EstimatedPerDiem,
            request.EstimatedTransportCost,
            request.RequestedAdvanceAmount,
            request.CurrencyCode,
            organizationId
        );

        _context.TravelRequests.Add(travelRequest);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<TravelRequestDto>(travelRequest);
    }
}
