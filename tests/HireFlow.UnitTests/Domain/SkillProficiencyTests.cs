using HireFlow.Domain.Entities;
using HireFlow.Domain.Enums;

namespace HireFlow.UnitTests.Domain;

public sealed class SkillProficiencyTests
{
    [Fact]
    public void SkillDefinition_Create_NormalisesAlias()
    {
        var skill = SkillDefinition.Create("reactjs");
        Assert.Equal("React", skill.StandardName);
    }

    [Fact]
    public void Profile_AddSkillWithProficiency_AddsAndUpdatesProficiency()
    {
        var student = Student.Create("Priya", "priya@example.edu");
        var profile = Profile.Create(student.Id, "Backend Developer");
        var python = SkillDefinition.Create("py");

        profile.AddSkill(python, SkillProficiency.Intermediate);
        Assert.Single(profile.ProfileSkills);
        Assert.Equal(SkillProficiency.Intermediate, profile.ProfileSkills.Single().ProficiencyLevel);

        profile.AddSkill(python, SkillProficiency.Advanced);
        Assert.Single(profile.ProfileSkills);
        Assert.Equal(SkillProficiency.Advanced, profile.ProfileSkills.Single().ProficiencyLevel);
    }

    [Fact]
    public void Profile_EnsureSkillsAreGrounded_RecognisesProfileSkills()
    {
        var student = Student.Create("Priya", "priya@example.edu");
        var profile = Profile.Create(student.Id, "Data Engineer");
        var sql = SkillDefinition.Create("sql");

        profile.AddSkill(sql, SkillProficiency.Intermediate);

        var ex = Record.Exception(() => profile.EnsureSkillsAreGrounded(["SQL"]));
        Assert.Null(ex);
    }
}