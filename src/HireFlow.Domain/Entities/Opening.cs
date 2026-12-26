using HireFlow.Domain.Events;
using HireFlow.Domain.ValueObjects;

namespace HireFlow.Domain.Entities;

public sealed class Opening
{
    private readonly List<Skill> _requiredSkills = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string? ExternalId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Location { get; private set; } = "Unspecified";
    public bool IsRemote { get; private set; }
    public DateTimeOffset PostedAtUtc { get; private set; }
    public Money Compensation { get; private set; } = Money.Of(0m);
    public bool IsActive { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<Skill> RequiredSkills => _requiredSkills.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Opening() { }

    private Opening(
        Guid id,
        Guid companyId,
        string title,
        string description,
        Money compensation,
        string location,
        bool isRemote,
        DateTimeOffset postedAtUtc,
        string? externalId)
    {
        Id = id;
        CompanyId = companyId;
        Title = title;
        Description = description;
        Compensation = compensation;
        Location = location;
        IsRemote = isRemote;
        PostedAtUtc = postedAtUtc;
        ExternalId = externalId;
        IsActive = true;
    }

    public static Opening Create(
        Guid companyId,
        string title,
        string description,
        Money compensation,
        string location = "Unspecified",
        bool isRemote = false,
        DateTimeOffset? postedAtUtc = null,
        string? externalId = null)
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

        var cleanLocation = string.IsNullOrWhiteSpace(location) ? "Unspecified" : location.Trim();
        return new Opening(
            Guid.NewGuid(),
            companyId,
            title.Trim(),
            description.Trim(),
            compensation,
            cleanLocation,
            isRemote,
            postedAtUtc ?? DateTimeOffset.UtcNow,
            string.IsNullOrWhiteSpace(externalId) ? null : externalId.Trim());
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