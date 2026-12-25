using System.Text.Json;

using HireFlow.DataGen.Generation;
using HireFlow.DataGen.Options;
using HireFlow.Infrastructure.Importers;
using HireFlow.UnitTests.Helpers;

using MsOptions = Microsoft.Extensions.Options.Options;

namespace HireFlow.UnitTests.DataGen;

public sealed class SyntheticDataGeneratorTests
{
    private readonly SkillDictionary _skills =
        SkillDictionary.LoadFromCsv(TestPathHelper.GetRepoFile("data", "skills.csv"));

    [Fact]
    public void Generate_WithSameSeed_ProducesIdenticalOutput()
    {
        var generator = new SyntheticDataGenerator(MsOptions.Create(new DataGenOptions()), _skills);

        var first = generator.Generate(seedOverride: 42);
        var second = generator.Generate(seedOverride: 42);

        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void Generate_WithDifferentSeeds_ProducesDifferentOutput()
    {
        var generator = new SyntheticDataGenerator(MsOptions.Create(new DataGenOptions()), _skills);

        var first = generator.Generate(seedOverride: 42);
        var second = generator.Generate(seedOverride: 99);

        Assert.NotEqual(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void Generate_DefaultOptions_ProducesExpectedCountsAndNormalisedSkills()
    {
        var generator = new SyntheticDataGenerator(MsOptions.Create(new DataGenOptions()), _skills);

        var dataset = generator.Generate(seedOverride: 42);

        Assert.Equal(300, dataset.Profiles.Count);
        Assert.Equal(1000, dataset.Openings.Count);
        Assert.Equal(4500, dataset.Feedback.Count);

        var allSkills = dataset.Profiles.SelectMany(p => p.Skills)
            .Concat(dataset.Openings.SelectMany(o => o.RequiredSkills));
        Assert.DoesNotContain("c sharp", allSkills);
        Assert.DoesNotContain("py", allSkills);
        Assert.DoesNotContain("ml", allSkills);
    }

    [Fact]
    public void Generate_FeedbackReflectsSteadyStudentPreferences()
    {
        var generator = new SyntheticDataGenerator(MsOptions.Create(new DataGenOptions()), _skills);
        var dataset = generator.Generate(seedOverride: 42);

        var profilesById = dataset.Profiles.ToDictionary(p => p.StudentId);
        var openingsById = dataset.Openings.ToDictionary(o => o.OpeningId);

        var remotePrefFeedback = dataset.Feedback
            .Where(f => profilesById[f.StudentId].PrefersRemote)
            .ToList();

        var remoteAcceptRate = remotePrefFeedback
            .Where(f => openingsById[f.OpeningId].IsRemote)
            .Average(f => f.Accepted ? 1.0 : 0.0);

        var onsiteAcceptRate = remotePrefFeedback
            .Where(f => !openingsById[f.OpeningId].IsRemote)
            .Average(f => f.Accepted ? 1.0 : 0.0);

        Assert.True(remoteAcceptRate > onsiteAcceptRate,
            $"Expected remote-preferring students to accept remote roles more often ({remoteAcceptRate:P1} vs {onsiteAcceptRate:P1}).");

        var techFeedback = dataset.Feedback
            .Where(f => profilesById[f.StudentId].PreferredTrack != "Sales")
            .ToList();

        var sameTrackAcceptRate = techFeedback
            .Where(f => profilesById[f.StudentId].PreferredTrack == openingsById[f.OpeningId].Track)
            .Average(f => f.Accepted ? 1.0 : 0.0);

        var salesAcceptRate = techFeedback
            .Where(f => openingsById[f.OpeningId].Track == "Sales")
            .Average(f => f.Accepted ? 1.0 : 0.0);

        Assert.True(sameTrackAcceptRate > salesAcceptRate,
            $"Expected tech students to accept same-track roles far more than sales roles ({sameTrackAcceptRate:P1} vs {salesAcceptRate:P1}).");
    }
}