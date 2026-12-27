using HireFlow.Domain.Enums;
using HireFlow.Domain.Events;
using HireFlow.Domain.Services;

namespace HireFlow.Domain.Entities;

public sealed class Application
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid OpeningId { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Application() { }

    private Application(Guid id, Guid studentId, Guid openingId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        StudentId = studentId;
        OpeningId = openingId;
        Status = ApplicationStatus.Saved;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public static Application Save(Guid studentId, Guid openingId, DateTimeOffset? createdAtUtc = null)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("StudentId is required.", nameof(studentId));
        }

        if (openingId == Guid.Empty)
        {
            throw new ArgumentException("OpeningId is required.", nameof(openingId));
        }

        return new Application(Guid.NewGuid(), studentId, openingId, createdAtUtc ?? DateTimeOffset.UtcNow);
    }

    public void MoveTo(ApplicationStatus nextStatus, DateTimeOffset? occurredAtUtc = null)
    {
        var previousStatus = Status;
        var validatedNext = ApplicationStatusMachine.Transition(previousStatus, nextStatus);
        var timestamp = occurredAtUtc ?? DateTimeOffset.UtcNow;

        Status = validatedNext;
        UpdatedAtUtc = timestamp;

        _domainEvents.Add(new ApplicationMoved(Id, StudentId, OpeningId, previousStatus, validatedNext, timestamp));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}