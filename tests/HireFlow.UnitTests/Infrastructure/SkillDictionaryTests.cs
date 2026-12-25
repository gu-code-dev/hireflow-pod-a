using HireFlow.Infrastructure.Importers;
using HireFlow.UnitTests.Helpers;

namespace HireFlow.UnitTests.Infrastructure;

public sealed class SkillDictionaryTests
{
    private readonly SkillDictionary _dictionary =
        SkillDictionary.LoadFromCsv(TestPathHelper.GetRepoFile("data", "skills.csv"));

    [Theory]
    [InlineData("ml", "Machine Learning")]
    [InlineData("machine learning", "Machine Learning")]
    [InlineData("c sharp", "C#")]
    [InlineData("csharp", "C#")]
    [InlineData("k8s", "Kubernetes")]
    [InlineData("powerbi", "Power BI")]
    [InlineData("b2b sales", "Sales")]
    public void Normalise_WhenAliasExistsInCsv_ReturnsStandardName(string raw, string expected)
    {
        var result = _dictionary.Normalise(raw);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ExtractSkillsFromText_ExtractsNormalisedSkillsWithoutPartialWordMatches()
    {
        var skills = _dictionary.ExtractSkillsFromText("Build html pages using py, ml, c#, and reactjs.");

        Assert.Contains("Python", skills);
        Assert.Contains("Machine Learning", skills);
        Assert.Contains("C#", skills);
        Assert.Contains("React", skills);
    }

    [Fact]
    public void ExtractSkillsFromText_DoesNotMatchMlInsideHtml()
    {
        var skills = _dictionary.ExtractSkillsFromText("Only html and css are required.");

        Assert.DoesNotContain("Machine Learning", skills);
    }
}