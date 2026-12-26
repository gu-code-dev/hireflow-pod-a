using HireFlow.Domain.Services;

namespace HireFlow.Domain.Entities;

public sealed class SkillDefinition
{
    public Guid Id { get; private set; }
    public string StandardName { get; private set; } = string.Empty;

    private SkillDefinition() { }

    private SkillDefinition(Guid id, string standardName)
    {
        Id = id;
        StandardName = standardName;
    }

    public static SkillDefinition Create(string rawSkillName)
    {
        var normalised = SkillNormaliser.Normalise(rawSkillName);
        return new SkillDefinition(Guid.NewGuid(), normalised);
    }
}