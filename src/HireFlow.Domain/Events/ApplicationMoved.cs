using HireFlow.Domain.Enums;

namespace HireFlow.Domain.Events;

public sealed record ApplicationMoved(
    Guid ApplicationId,
    Guid StudentId,
    Guid OpeningId,
    ApplicationStatus From,
    ApplicationStatus To,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;