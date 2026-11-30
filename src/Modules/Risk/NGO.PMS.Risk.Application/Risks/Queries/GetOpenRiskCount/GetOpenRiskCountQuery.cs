using MediatR;

namespace NGO.PMS.Risk.Application.Risks.Queries.GetOpenRiskCount;

public sealed record GetOpenRiskCountQuery : IRequest<int>;
