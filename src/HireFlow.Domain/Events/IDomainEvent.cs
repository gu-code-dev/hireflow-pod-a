namespace HireFlow.Domain.Events;

public interface IDomainEvent
{
    DateTimeOffset OccurredAtUtc { get; }
}