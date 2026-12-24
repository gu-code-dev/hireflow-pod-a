using HireFlow.Domain.Exceptions;
using HireFlow.Domain.ValueObjects;

namespace HireFlow.Domain.Entities;

public sealed class Profile
{
    private readonly List<Skill> _skills = [];
    private readonly List<Experience> _experiences = [];
    private readonly List<Project> _projects = [];

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public string Headline { get; private set; }
    public string Summary { get; private set; }
    public IReadOnlyCollection<Skill> Skills => _skills.AsReadOnly();
    public IReadOnlyCollection<Experience> Experiences => _experiences.AsReadOnly();
    public IReadOnlyCollection<Project> Projects => _projects.AsReadOnly();

    private Profile(Guid id, Guid studentId, string headline, string summary)
    {
        Id = id;
        StudentId = studentId;
        Headline = headline;
        Summary = summary;
    }

    public static Profile Create(Guid studentId, string headline, string summary = "")
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("StudentId is required.", nameof(studentId));
        }

        if (string.IsNullOrWhiteSpace(headline))
        {
            throw new ArgumentException("Headline is required.", nameof(headline));
        }

        return new Profile(Guid.NewGuid(), studentId, headline.Trim(), summary.Trim());
    }

    public void AddSkill(string rawSkillName)
    {
        var skill = Skill.Of(rawSkillName);
        if (!_skills.Contains(skill))
        {
            _skills.Add(skill);
        }
    }

    public void AddExperience(Experience experience)
    {
        ArgumentNullException.ThrowIfNull(experience);

        if (experience.ProfileId != Id)
        {
            throw new InvalidOperationException("Experience does not belong to this profile.");
        }

        _experiences.Add(experience);
    }

    public void AddProject(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (project.ProfileId != Id)
        {
            throw new InvalidOperationException("Project does not belong to this profile.");
        }

        _projects.Add(project);
    }

    public void EnsureSkillsAreGrounded(IEnumerable<string> claimedSkills)
    {
        ArgumentNullException.ThrowIfNull(claimedSkills);

        var grounded = _skills
            .Concat(_projects.SelectMany(p => p.Skills))
            .ToHashSet();

        foreach (var raw in claimedSkills)
        {
            var normalised = Skill.Of(raw);
            if (!grounded.Contains(normalised))
            {
                throw new FabricatedContentException(
                    "Skills",
                    $"Claimed skill '{normalised.StandardName}' is not backed by the student's profile.");
            }
        }
    }
}