using HireFlow.Domain.Services;

namespace HireFlow.Domain.ValueObjects;

public sealed record Skill(string StandardName)
{
    public static Skill Of(string rawName) => new(SkillNormaliser.Normalise(rawName));
}