using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Application.DTOs;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Application.Features.TravelRequests.Queries;

public record GetTravelRequestsQuery(
    TravelRequestStatus? Status = null,
    Guid? EmployeeId = null,
    Guid? ProjectId = null) : IRequest<List<TravelRequestDto>>;

public class GetTravelRequestsQueryHandler : IRequestHandler<GetTravelRequestsQuery, List<TravelRequestDto>>
{
    private readonly ITravelDbContext _context;
    private readonly IMapper _mapper;

    public GetTravelRequestsQueryHandler(ITravelDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<TravelRequestDto>> Handle(GetTravelRequestsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.TravelRequests.AsQueryable();

        if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status.Value);

        if (request.EmployeeId.HasValue)
            query = query.Where(x => x.EmployeeId == request.EmployeeId.Value);

        if (request.ProjectId.HasValue)
            query = query.Where(x => x.ProjectId == request.ProjectId.Value);

        var requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<TravelRequestDto>>(requests);
    }
}
