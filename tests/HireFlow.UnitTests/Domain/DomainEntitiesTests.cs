using HireFlow.Domain.Entities;
using HireFlow.Domain.Events;
using HireFlow.Domain.Exceptions;
using HireFlow.Domain.ValueObjects;

namespace HireFlow.UnitTests.Domain;

public sealed class DomainEntitiesTests
{
    [Fact]
    public void Money_Of_WhenNegative_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.Of(-1m));
    }

    [Fact]
    public void Money_Of_WhenValid_CreatesValueObjectWithUpperCaseCurrency()
    {
        var salary = Money.Of(1200000m, " inr ");

        Assert.Equal(1200000m, salary.Amount);
        Assert.Equal("INR", salary.Currency);
    }

    [Fact]
    public void Profile_AddSkill_DeduplicatesNormalisedAliases()
    {
        var student = Student.Create("Priya Sharma", "priya@example.com");
        var profile = Profile.Create(student.Id, "Backend Developer");

        profile.AddSkill("C#");
        profile.AddSkill("c sharp");
        profile.AddSkill("CSharp");

        var skill = Assert.Single(profile.Skills);
        Assert.Equal("C#", skill.StandardName);
    }

    [Fact]
    public void Profile_EnsureSkillsAreGrounded_WhenClaimedSkillIsMissing_ThrowsFabricatedContentException()
    {
        var student = Student.Create("Priya Sharma", "priya@example.com");
        var profile = Profile.Create(student.Id, "Full Stack Developer");
        profile.AddSkill("ReactJS");

        var ex = Assert.Throws<FabricatedContentException>(() =>
            profile.EnsureSkillsAreGrounded(["react.js", "Kubernetes"]));

        Assert.Equal("Skills", ex.ContentField);
    }

    [Fact]
    public void Profile_EnsureSkillsAreGrounded_WhenSkillsExistOnProfileOrProject_Succeeds()
    {
        var student = Student.Create("Priya Sharma", "priya@example.com");
        var profile = Profile.Create(student.Id, "Full Stack Developer");
        profile.AddSkill("C#");

        var project = Project.Create(profile.Id, "HireFlow", "Job search tracker");
        project.AddSkill("ReactJS");
        profile.AddProject(project);

        var exception = Record.Exception(() =>
            profile.EnsureSkillsAreGrounded(["c sharp", "react.js"]));

        Assert.Null(exception);
    }

    [Fact]
    public void Opening_PublishShortlist_RaisesShortlistReadyEvent()
    {
        var company = Company.Create("TCS", "IT Services");
        var opening = Opening.Create(company.Id, "Software Engineer", "Backend .NET role", Money.Of(700000m));
        var appId1 = Guid.NewGuid();
        var appId2 = Guid.NewGuid();

        var shortlistEvent = opening.PublishShortlist([appId1, appId2, appId1]);

        Assert.Equal(opening.Id, shortlistEvent.OpeningId);
        Assert.Equal(2, shortlistEvent.ApplicationIds.Count);
        Assert.Contains(shortlistEvent, opening.DomainEvents);
        Assert.IsType<ShortlistReady>(Assert.Single(opening.DomainEvents));
    }

    [Fact]
    public void Opening_PublishShortlist_WhenEmpty_ThrowsArgumentException()
    {
        var company = Company.Create("TCS", "IT Services");
        var opening = Opening.Create(company.Id, "Software Engineer", "Backend .NET role", Money.Of(700000m));

        Assert.Throws<ArgumentException>(() => opening.PublishShortlist([]));
    }

    [Fact]
    public void Experience_Create_WhenEndDateBeforeStartDate_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Experience.Create(
                Guid.NewGuid(),
                "Infosys",
                "Intern",
                new DateOnly(2026, 6, 1),
                new DateOnly(2026, 5, 1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Feedback_Create_WhenRatingOutOfRange_ThrowsArgumentOutOfRangeException(int invalidRating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Feedback.Create(Guid.NewGuid(), invalidRating, "Good technical round."));
    }

    [Fact]
    public void WeeklyPlan_Create_WhenTargetIsZeroOrNegative_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WeeklyPlan.Create(Guid.NewGuid(), new DateOnly(2026, 12, 21), 0));
    }

    [Fact]
    public void WeeklyPlan_RecordApplicationSubmitted_IncrementsCompletedCount()
    {
        var plan = WeeklyPlan.Create(Guid.NewGuid(), new DateOnly(2026, 12, 21), 5);
        plan.AddGoal("Apply to 5 .NET roles");
        plan.RecordApplicationSubmitted();

        Assert.Equal(1, plan.CompletedApplications);
        Assert.Single(plan.Goals);
    }

    [Fact]
    public void Student_Create_WhenEmailInvalid_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Student.Create("Priya Sharma", "not-an-email"));
    }
}