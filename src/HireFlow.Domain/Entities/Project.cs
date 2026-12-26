using HireFlow.Domain.ValueObjects;

namespace HireFlow.Domain.Entities;

public sealed class Project
{
    private readonly List<Skill> _skills = [];

    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? RepositoryUrl { get; private set; }
    public IReadOnlyCollection<Skill> Skills => _skills.AsReadOnly();

    private Project() { }

    private Project(Guid id, Guid profileId, string name, string description, string? repositoryUrl)
    {
        Id = id;
        ProfileId = profileId;
        Name = name;
        Description = description;
        RepositoryUrl = repositoryUrl;
    }

    public static Project Create(Guid profileId, string name, string description, string? repositoryUrl = null)
    {
        if (profileId == Guid.Empty)
        {
            throw new ArgumentException("ProfileId is required.", nameof(profileId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Project name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Project description is required.", nameof(description));
        }

        return new Project(Guid.NewGuid(), profileId, name.Trim(), description.Trim(), repositoryUrl?.Trim());
    }

    public void AddSkill(string rawSkillName)
    {
        var skill = Skill.Of(rawSkillName);
        if (!_skills.Contains(skill))
        {
            _skills.Add(skill);
        }
    }
}