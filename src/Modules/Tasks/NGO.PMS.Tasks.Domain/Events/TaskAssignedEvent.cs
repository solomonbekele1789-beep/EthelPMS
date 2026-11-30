using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Tasks.Domain.Events;

public sealed record TaskAssignedEvent(
    Guid TaskId,
    Guid ProjectId,
    string TaskTitle,
    Guid AssignedToUserId,
    string AssignedToName) : IDomainEvent;
