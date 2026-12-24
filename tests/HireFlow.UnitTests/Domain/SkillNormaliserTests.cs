using HireFlow.Domain.Services;
using HireFlow.Domain.ValueObjects;

namespace HireFlow.UnitTests.Domain;

public sealed class SkillNormaliserTests
{
    [Theory]
    [InlineData("C#", "C#")]
    [InlineData("c sharp", "C#")]
    [InlineData("CSharp", "C#")]
    [InlineData("  c#  ", "C#")]
    [InlineData("ReactJS", "React")]
    [InlineData("react.js", "React")]
    [InlineData("REACT", "React")]
    [InlineData("node.js", "Node.js")]
    [InlineData("NodeJS", "Node.js")]
    [InlineData("dotnet", ".NET")]
    [InlineData(".net", ".NET")]
    [InlineData("asp.net core", "ASP.NET Core")]
    [InlineData("ts", "TypeScript")]
    [InlineData("py", "Python")]
    [InlineData("k8s", "Kubernetes")]
    [InlineData("SQL Server", "SQL Server")]
    [InlineData("mssql", "SQL Server")]
    public void Normalise_WhenAliasProvided_ReturnsStandardName(string rawSkill, string expected)
    {
        var result = SkillNormaliser.Normalise(rawSkill);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalise_WhenEmptyOrWhitespace_ThrowsArgumentException(string rawSkill)
    {
        Assert.Throws<ArgumentException>(() => SkillNormaliser.Normalise(rawSkill));
    }

    [Fact]
    public void Skill_Of_NormalisesAndSupportsRecordEquality()
    {
        var first = Skill.Of("ReactJS");
        var second = Skill.Of("react.js");

        Assert.Equal(first, second);
        Assert.Equal("React", first.StandardName);
    }

    [Fact]
    public void Normalise_WhenUnknownSkill_TrimsAndCollapsesWhitespace()
    {
        var result = SkillNormaliser.Normalise("  GraphQL   Federation  ");

        Assert.Equal("GraphQL Federation", result);
    }
}