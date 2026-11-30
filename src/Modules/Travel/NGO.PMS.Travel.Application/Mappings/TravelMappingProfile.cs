using AutoMapper;
using NGO.PMS.Travel.Application.DTOs;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Application.Mappings;

public class TravelMappingProfile : Profile
{
    public TravelMappingProfile()
    {
        CreateMap<PerDiemRate, PerDiemRateDto>();
        CreateMap<TravelRequest, TravelRequestDto>();
        CreateMap<TravelAdvance, TravelAdvanceDto>();
        CreateMap<ExpenseSettlement, ExpenseSettlementDto>();
        CreateMap<SettlementLineItem, SettlementLineItemDto>();
        CreateMap<MissionReport, MissionReportDto>();
    }
}
