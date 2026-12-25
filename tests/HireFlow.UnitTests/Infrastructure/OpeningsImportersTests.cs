using HireFlow.Infrastructure.Importers;
using HireFlow.UnitTests.Helpers;

using MsOptions = Microsoft.Extensions.Options.Options;

namespace HireFlow.UnitTests.Infrastructure;

public sealed class OpeningsImportersTests
{
    private readonly SkillDictionary _skills =
        SkillDictionary.LoadFromCsv(TestPathHelper.GetRepoFile("data", "skills.csv"));

    [Fact]
    public void GreenhouseImporter_SampleFeed_LoadsAllOpeningsAndNormalisesSkills()
    {
        var importer = new GreenhouseFeedImporter(MsOptions.Create(new ImporterOptions()), _skills);
        var path = TestPathHelper.GetRepoFile("data", "sample-feeds", "greenhouse.json");

        var result = importer.Import(path);

        Assert.Equal(5, result.SuccessCount);
        Assert.Equal(0, result.ErrorCount);
        Assert.Equal(2, result.Openings.Count(o => o.IsRemote));
        Assert.Contains(result.Openings, o => o.Skills.Contains("C#") && o.Skills.Contains("ASP.NET Core"));
        Assert.Contains(result.Openings, o => o.Skills.Contains("Machine Learning") && o.Skills.Contains("Python"));
    }

    [Fact]
    public void LeverImporter_SampleFeed_LoadsAllOpeningsAndNormalisesSkills()
    {
        var importer = new LeverFeedImporter(MsOptions.Create(new ImporterOptions()), _skills);
        var path = TestPathHelper.GetRepoFile("data", "sample-feeds", "lever.json");

        var result = importer.Import(path);

        Assert.Equal(4, result.SuccessCount);
        Assert.Equal(0, result.ErrorCount);
        Assert.Equal(2, result.Openings.Count(o => o.IsRemote));
        Assert.Contains(result.Openings, o => o.Skills.Contains("Machine Learning") && o.Skills.Contains("LLMs"));
        Assert.Contains(result.Openings, o => o.Skills.Contains("Power BI") && o.Skills.Contains("PostgreSQL"));
    }

    [Fact]
    public void CsvImporter_SampleFeed_ReportsBadRowsAndKeepsGoing()
    {
        var importer = new CsvOpeningsImporter(MsOptions.Create(new ImporterOptions()), _skills);
        var path = TestPathHelper.GetRepoFile("data", "sample-feeds", "openings.csv");

        var result = importer.Import(path);

        Assert.Equal(4, result.SuccessCount);
        Assert.Equal(2, result.ErrorCount);
        Assert.Contains(result.Errors, e => e.RowNumber == 4);
        Assert.Contains(result.Errors, e => e.RowNumber == 5);
        Assert.Contains(result.Openings, o => o.ExternalId == "csv-1" && o.Skills.Contains("C#"));
        Assert.Contains(result.Openings, o => o.ExternalId == "csv-2" && o.Skills.Contains("Machine Learning"));
    }

    [Fact]
    public void GreenhouseImporter_MalformedEntry_RecordsErrorAndImportsValidEntries()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"gh-test-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempFile, """
                {
                  "jobs": [
                    { "id": 1, "title": "", "content": "c#" },
                    { "id": 2, "title": "Valid .NET Role", "location": { "name": "Remote" }, "content": "c sharp, docker" }
                  ]
                }
                """);

            var importer = new GreenhouseFeedImporter(MsOptions.Create(new ImporterOptions()), _skills);
            var result = importer.Import(tempFile);

            Assert.Equal(1, result.SuccessCount);
            Assert.Equal(1, result.ErrorCount);
            Assert.Equal("Valid .NET Role", result.Openings[0].Title);
            Assert.Contains("C#", result.Openings[0].Skills);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}