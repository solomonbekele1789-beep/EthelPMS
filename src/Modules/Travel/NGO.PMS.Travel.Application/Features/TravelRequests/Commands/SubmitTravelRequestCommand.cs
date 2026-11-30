using AutoMapper;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Application.DTOs;

namespace NGO.PMS.Travel.Application.Features.TravelRequests.Commands;

public record SubmitTravelRequestCommand(Guid Id) : IRequest<TravelRequestDto>;

public class SubmitTravelRequestCommandValidator : AbstractValidator<SubmitTravelRequestCommand>
{
    public SubmitTravelRequestCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public class SubmitTravelRequestCommandHandler : IRequestHandler<SubmitTravelRequestCommand, TravelRequestDto>
{
    private readonly ITravelDbContext _context;
    private readonly IMapper _mapper;

    public SubmitTravelRequestCommandHandler(ITravelDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<TravelRequestDto> Handle(SubmitTravelRequestCommand request, CancellationToken cancellationToken)
    {
        var travelRequest = await _context.TravelRequests.FindAsync(new object[] { request.Id }, cancellationToken);

        if (travelRequest == null)
            throw new NotFoundException("TravelRequest", request.Id);

        travelRequest.Submit();
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<TravelRequestDto>(travelRequest);
    }
}
