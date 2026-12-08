using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Services;

public interface IEventIngestionChannel
{
    bool TryWrite(SystemEventDto dto);
}
