using AutoMapper;
using FluentValidation;
using MediatR;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Application.DTOs;

namespace NGO.PMS.Travel.Application.Features.TravelRequests.Commands;

public record ApproveTravelRequestCommand(Guid Id, Guid ApproverId) : IRequest<TravelRequestDto>;

public class ApproveTravelRequestCommandValidator : AbstractValidator<ApproveTravelRequestCommand>
{
    public ApproveTravelRequestCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ApproverId).NotEmpty();
    }
}

public class ApproveTravelRequestCommandHandler : IRequestHandler<ApproveTravelRequestCommand, TravelRequestDto>
{
    private readonly ITravelDbContext _context;
    private readonly IMapper _mapper;

    public ApproveTravelRequestCommandHandler(ITravelDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<TravelRequestDto> Handle(ApproveTravelRequestCommand request, CancellationToken cancellationToken)
    {
        var travelRequest = await _context.TravelRequests.FindAsync(new object[] { request.Id }, cancellationToken);

        if (travelRequest == null)
            throw new NotFoundException("TravelRequest", request.Id);

        travelRequest.Approve(request.ApproverId);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<TravelRequestDto>(travelRequest);
    }
}
