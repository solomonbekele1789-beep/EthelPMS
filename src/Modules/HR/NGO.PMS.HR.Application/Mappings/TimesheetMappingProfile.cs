using AutoMapper;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Domain.Entities;

namespace NGO.PMS.HR.Application.Mappings;

public class TimesheetMappingProfile : Profile
{
    public TimesheetMappingProfile()
    {
        CreateMap<Timesheet, TimesheetDto>();
        CreateMap<TimesheetEntry, TimesheetEntryDto>();
        CreateMap<AttendanceRecord, AttendanceRecordDto>();
        CreateMap<PublicHoliday, PublicHolidayDto>();
    }
}
