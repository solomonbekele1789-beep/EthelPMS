using System.Text.Json;

namespace NGO.PMS.SharedKernel.Outbox;

/// <summary>
/// Outbox message stored per-module schema for reliable cross-module event delivery.
/// The Hangfire relay job picks up unprocessed messages and publishes them.
/// </summary>
public class OutboxMessage
{
    public const int MaxRetries = 3;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }

    public bool IsDeadLetter => ProcessedAt == null && RetryCount >= MaxRetries;

    /// <summary>
    /// Creates an OutboxMessage from an integration event, serializing the payload to JSON.
    /// Call this from domain event handlers before the DbContext commits.
    /// </summary>
    public static OutboxMessage From<TEvent>(TEvent integrationEvent)
        where TEvent : IIntegrationEvent
    {
        var runtimeType = integrationEvent.GetType();
        return new OutboxMessage
        {
            Id            = integrationEvent.EventId,
            OrganizationId = integrationEvent.OrganizationId,
            EventType     = runtimeType.AssemblyQualifiedName ?? runtimeType.FullName ?? runtimeType.Name,
            Payload       = JsonSerializer.Serialize(integrationEvent, runtimeType),
            CreatedAt     = integrationEvent.OccurredOn,
        };
    }
}
