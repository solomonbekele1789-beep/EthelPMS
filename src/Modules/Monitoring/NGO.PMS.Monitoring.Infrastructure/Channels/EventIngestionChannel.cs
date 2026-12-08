using System.Threading.Channels;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;

namespace NGO.PMS.Monitoring.Infrastructure.Channels;

public sealed class EventIngestionChannel : IEventIngestionChannel
{
    private readonly Channel<SystemEventDto> _channel;

    public EventIngestionChannel()
    {
        _channel = Channel.CreateBounded<SystemEventDto>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public bool TryWrite(SystemEventDto dto) => _channel.Writer.TryWrite(dto);

    public ChannelReader<SystemEventDto> Reader => _channel.Reader;
}
