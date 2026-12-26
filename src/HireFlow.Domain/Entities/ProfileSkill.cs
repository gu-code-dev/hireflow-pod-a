using HireFlow.Domain.Enums;

namespace HireFlow.Domain.Entities;

public sealed class ProfileSkill
{
    public Guid ProfileId { get; private set; }
    public Guid SkillId { get; private set; }
    public SkillProficiency ProficiencyLevel { get; private set; }

    public Profile? Profile { get; private set; }
    public SkillDefinition? Skill { get; private set; }

    private ProfileSkill() { }

    private ProfileSkill(Guid profileId, Guid skillId, SkillProficiency proficiencyLevel, SkillDefinition? skill = null)
    {
        ProfileId = profileId;
        SkillId = skillId;
        ProficiencyLevel = proficiencyLevel;
        Skill = skill;
    }

    public static ProfileSkill Create(Guid profileId, SkillDefinition skill, SkillProficiency proficiencyLevel)
    {
        if (profileId == Guid.Empty)
        {
            throw new ArgumentException("ProfileId is required.", nameof(profileId));
        }

        ArgumentNullException.ThrowIfNull(skill);

        if (!Enum.IsDefined(proficiencyLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(proficiencyLevel), "Invalid skill proficiency level.");
        }

        return new ProfileSkill(profileId, skill.Id, proficiencyLevel, skill);
    }

    public void UpdateProficiency(SkillProficiency proficiencyLevel)
    {
        if (!Enum.IsDefined(proficiencyLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(proficiencyLevel), "Invalid skill proficiency level.");
        }

        ProficiencyLevel = proficiencyLevel;
    }
}