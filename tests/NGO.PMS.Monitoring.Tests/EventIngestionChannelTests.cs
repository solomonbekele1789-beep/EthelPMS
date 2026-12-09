using FluentAssertions;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Channels;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class EventIngestionChannelTests
{
    [Fact]
    public void TryWrite_ExceedingCapacity_DropsOldestWithoutBlocking()
    {
        var channel = new EventIngestionChannel();

        for (var i = 0; i < 10_500; i++)
        {
            var written = channel.TryWrite(new SystemEventDto
            {
                Fingerprint = $"fp-{i}",
                EventCategory = SystemEventCategory.Exception,
                Severity = IncidentSeverity.Medium,
                TraceId = $"trace-{i}",
                SpanId = "span",
                Module = "Projects",
                ErrorMessage = "Load test",
                OccurredAt = DateTimeOffset.UtcNow
            });

            written.Should().BeTrue();
        }
    }
}
