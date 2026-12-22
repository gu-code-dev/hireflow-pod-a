namespace HireFlow.Domain.Events;

public sealed record ShortlistReady(
    Guid OpeningId,
    IReadOnlyCollection<Guid> ApplicationIds,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;