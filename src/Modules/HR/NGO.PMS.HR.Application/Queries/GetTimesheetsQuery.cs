using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.Application.Queries;

public record GetTimesheetsQuery(
    Guid? EmployeeId = null,
    int? Year = null,
    int? Month = null,
    TimesheetStatus? Status = null) : IRequest<List<TimesheetDto>>;

public class GetTimesheetsQueryHandler : IRequestHandler<GetTimesheetsQuery, List<TimesheetDto>>
{
    private readonly IHrDbContext _db;
    private readonly IMapper _mapper;

    public GetTimesheetsQueryHandler(IHrDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    public async Task<List<TimesheetDto>> Handle(GetTimesheetsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Timesheets
            .Include(t => t.Entries)
            .AsQueryable();

        if (request.EmployeeId.HasValue)
            query = query.Where(t => t.EmployeeId == request.EmployeeId.Value);

        if (request.Year.HasValue)
            query = query.Where(t => t.PeriodYear == request.Year.Value);

        if (request.Month.HasValue)
            query = query.Where(t => t.PeriodMonth == request.Month.Value);

        if (request.Status.HasValue)
            query = query.Where(t => t.Status == request.Status.Value);

        var timesheets = await query
            .OrderByDescending(t => t.PeriodYear)
            .ThenByDescending(t => t.PeriodMonth)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<TimesheetDto>>(timesheets);
    }
}
