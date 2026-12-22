using HireFlow.Domain.Events;
using HireFlow.Domain.ValueObjects;

namespace HireFlow.Domain.Entities;

public sealed class Opening
{
    private readonly List<Skill> _requiredSkills = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public Money Compensation { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<Skill> RequiredSkills => _requiredSkills.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Opening(Guid id, Guid companyId, string title, string description, Money compensation)
    {
        Id = id;
        CompanyId = companyId;
        Title = title;
        Description = description;
        Compensation = compensation;
        IsActive = true;
    }

    public static Opening Create(Guid companyId, string title, string description, Money compensation)
    {
        if (companyId == Guid.Empty)
        {
            throw new ArgumentException("CompanyId is required.", nameof(companyId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Opening title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Opening description is required.", nameof(description));
        }

        ArgumentNullException.ThrowIfNull(compensation);

        return new Opening(Guid.NewGuid(), companyId, title.Trim(), description.Trim(), compensation);
    }

    public void AddRequiredSkill(string rawSkillName)
    {
        var skill = Skill.Of(rawSkillName);
        if (!_requiredSkills.Contains(skill))
        {
            _requiredSkills.Add(skill);
        }
    }

    public void Close() => IsActive = false;

    public ShortlistReady PublishShortlist(IEnumerable<Guid> applicationIds, DateTimeOffset? occurredAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(applicationIds);

        var ids = applicationIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            throw new ArgumentException("Shortlist must contain at least one application id.", nameof(applicationIds));
        }

        var domainEvent = new ShortlistReady(Id, ids.AsReadOnly(), occurredAtUtc ?? DateTimeOffset.UtcNow);
        _domainEvents.Add(domainEvent);
        return domainEvent;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}